using System.Collections.Generic;
using LordBreakerX.AttackSystem;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.AI;

public class MonsterAttackAnimator : MonoBehaviour
{
    private const string LOCOMOTION = "Locomotion";
    private const string LOCOMOTION_SPEED = "LocomotionSpeed";
    private const string ATTACK_SPEED = "AttackSpeed";

    private static readonly int LocomotionHash = Animator.StringToHash(LOCOMOTION);
    private static readonly int LocomotionSpeedHash = Animator.StringToHash(LOCOMOTION_SPEED);
    private static readonly int AttackSpeedHash = Animator.StringToHash(ATTACK_SPEED);

    [SerializeField] private AttackController _attackController;
    [SerializeField] private NavMeshAgent _agent;
    [SerializeField] private Animator _animator;
    [SerializeField] private NetworkAnimator _networkAnimator;
    [SerializeField] private float _arriveDistance = 1f;
    [SerializeField] private AttackAnimationEntry[] _entries;
    [SerializeField, Range(0.25f, 2f)] private float _walkAnimSpeed = 1f;
    [SerializeField, Range(0.25f, 2f)] private float _runAnimSpeed = 1f;
    [SerializeField, Range(0f, 1f)] private float _locomotionDamp = 0.15f;
    [SerializeField, Min(0f)] private float _movingThreshold = 0.1f;

    [Header("Specials: Blackhole, Swarm, Death")]
    [SerializeField] private Transform _leftHand;
    [SerializeField] private Transform _mouth;
    [SerializeField] private GameObject _modelAsset;
    [SerializeField] private AnimationClip _deathClip;

    [Header("Preview only (leave empty to use the game VFX)")]
    [SerializeField] private GameObject _previewOrb;

    // Values taken from the Blender preview of Blackhole_C_Sling (rig space, converted to Unity axes).
    private static readonly Vector3 OrbOffset = new Vector3(0.35f, 1.25f, 1.05f);

    private Dictionary<System.Type, AttackAnimationEntry> _entriesByType;
    private AttackAnimationEntry _currentEntry;
    private bool _fired;
    private int _framesSinceStart;
    private float _activeClock;
    private int _nextRepeatIndex = 1;
    private bool _hasLocomotionParameter;
    private bool _hasLocomotionSpeedParameter;
    private bool _hasAttackSpeedParameter;
    private ScriptableAttack _charging;
    private float _releaseAt;
    private float _chargeStartedAt;
    private GameObject _orb;

    private void Awake()
    {
        CacheFloatParameters();
        _entriesByType = new Dictionary<System.Type, AttackAnimationEntry>();

        if (_entries == null)
            return;

        foreach (AttackAnimationEntry entry in _entries)
        {
            if (entry == null || entry.attack == null)
                continue;

            System.Type attackType = entry.attack.GetType();
            if (!_entriesByType.ContainsKey(attackType))
                _entriesByType.Add(attackType, entry);
        }
    }

    private void OnEnable()
    {
        _attackController.AttackStarted += HandleStarted;
        _attackController.AttackStopped += HandleStopped;
    }

    private void OnDisable()
    {
        _attackController.AttackStarted -= HandleStarted;
        _attackController.AttackStopped -= HandleStopped;
        _charging = null;
        DiscardOrb();
    }

    private void HandleStarted(ScriptableAttack attack)
    {
        _currentEntry = FindEntry(attack);
        _fired = false;
        _framesSinceStart = 0;
        _activeClock = 0f;
        _nextRepeatIndex = 1;

        if (_currentEntry != null && _currentEntry.moment == TriggerMoment.OnStart)
            Fire(_currentEntry);
    }

    private void HandleStopped(ScriptableAttack attack)
    {
        if (_charging == attack)
        {
            _charging = null;
            DiscardOrb();
        }

        if (_currentEntry != null && _currentEntry.moment == TriggerMoment.OnEnd && !_fired)
            Fire(_currentEntry);

        _currentEntry = null;
        _activeClock = 0f;
        _nextRepeatIndex = 1;
    }

    private void Update()
    {
        if (!_attackController.IsServer)
            return;

        UpdateLocomotion();
        UpdateAttackAnimation();
    }

    private void LateUpdate()
    {
        if (_orb == null)
            return;

        // Grows from Blender frame 12 to frame 22, same as the preview.
        float frame = (Time.time - _chargeStartedAt) * 24f + 1f;
        float scale = _animator.transform.lossyScale.y;
        _orb.transform.localScale = Vector3.one * (Mathf.Clamp((frame - 12f) / 10f, 0f, 0.92f) * scale);
        _orb.transform.position = _leftHand.position + _animator.transform.rotation * (OrbOffset * scale);

        if (Time.time >= _releaseAt)
            AttachOrbToBlackhole();
    }

    // Called by BlackholeAttack and BugAttack every frame until it returns true.
    // The first call starts the wind-up animation.
    public bool ReadyToRelease(ScriptableAttack attack, out Vector3 origin)
    {
        bool sling = attack is BlackholeAttack;
        origin = (sling ? _leftHand : _mouth).position;
        if (_charging != attack)
        {
            _charging = attack;
            if (_hasAttackSpeedParameter)
                _animator.SetFloat(AttackSpeedHash, 1f);
            SetTrigger(sling ? "Blackhole_C_Sling" : "Swarm_A_Exhale");
            // The sling opens on Blender frame 35. Exhalation begins on frame 20.
            _releaseAt = Time.time + (sling ? 34f : 19f) / 24f;
            _chargeStartedAt = Time.time;
            DiscardOrb();
            if (sling && _previewOrb != null)
                _orb = Instantiate(_previewOrb);
        }
        return Time.time >= _releaseAt;
    }

    // Plays Death_A on a visual copy, because the monster itself is despawned on death.
    public void ShowDeath()
    {
        Transform source = _animator.transform;
        GameObject body = Instantiate(_modelAsset, source.position, source.rotation);
        body.transform.localScale = source.lossyScale;
        var copies = body.GetComponentsInChildren<SkinnedMeshRenderer>();
        foreach (SkinnedMeshRenderer original in _animator.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            foreach (SkinnedMeshRenderer copy in copies)
                if (copy.name == original.name)
                {
                    copy.sharedMaterials = original.sharedMaterials;
                    break;
                }
        }
        Animator animator = body.GetComponent<Animator>();
        animator.runtimeAnimatorController = _animator.runtimeAnimatorController;
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.Play("Base Layer.Death_A", 0, 0f);
        animator.Update(0f);
        Destroy(body, _deathClip.length + 0.2f);
    }

    // The attack spawns the blackhole during Update, so it already exists here.
    private void AttachOrbToBlackhole()
    {
        BlackholeController closest = null;
        foreach (BlackholeController blackhole in FindObjectsByType<BlackholeController>(FindObjectsSortMode.None))
            if (closest == null || (blackhole.transform.position - _leftHand.position).sqrMagnitude
                    < (closest.transform.position - _leftHand.position).sqrMagnitude)
                closest = blackhole;

        if (closest == null)
            return;

        foreach (Renderer vfx in closest.GetComponentsInChildren<Renderer>())
            vfx.enabled = false;

        _orb.transform.position = closest.transform.position;
        _orb.transform.SetParent(closest.transform, true);
        _orb = null;
    }

    private void DiscardOrb()
    {
        if (_orb != null)
            Destroy(_orb);
        _orb = null;
    }

    private void UpdateLocomotion()
    {
        if (_animator == null || _agent == null)
            return;

        bool moving = _agent.velocity.magnitude > _movingThreshold;
        float target = moving ? (_attackController.IsAttacking ? 2f : 1f) : 0f;
        if (_hasLocomotionParameter)
            _animator.SetFloat(LocomotionHash, target, _locomotionDamp, Time.deltaTime);

        float current = _hasLocomotionParameter ? _animator.GetFloat(LocomotionHash) : 0f;
        float speed = current > 1f
            ? Mathf.Lerp(_walkAnimSpeed, _runAnimSpeed, Mathf.Clamp01(current - 1f))
            : _walkAnimSpeed;

        if (_hasLocomotionSpeedParameter)
            _animator.SetFloat(LocomotionSpeedHash, speed);
    }

    private void UpdateAttackAnimation()
    {
        if (_currentEntry == null || _currentEntry.moment != TriggerMoment.OnArrive)
            return;

        bool arrived = !_agent.pathPending && _agent.remainingDistance <= _arriveDistance;
        if (_framesSinceStart >= 1 && arrived)
        {
            if (_currentEntry.repeatWhileActive)
            {
                _activeClock += Time.deltaTime;
                TryFireRepeatingEntry(_currentEntry);
            }
            else if (!_fired)
            {
                Fire(_currentEntry);
            }
        }

        _framesSinceStart++;
    }

    private void TryFireRepeatingEntry(AttackAnimationEntry entry)
    {
        float speed = entry.speed > 0f ? entry.speed : 1f;
        float repeatInterval = entry.repeatInterval > 0f ? entry.repeatInterval : 2f;
        float shotTime = _nextRepeatIndex * repeatInterval;
        float triggerTime = Mathf.Max(0f, shotTime - entry.releaseTime / speed);

        if (_activeClock < triggerTime)
            return;

        Fire(entry);
        _nextRepeatIndex++;
    }

    private void Fire(AttackAnimationEntry entry)
    {
        _fired = true;

        if (entry == null || string.IsNullOrEmpty(entry.trigger))
            return;

        float speed = entry.speed > 0f ? entry.speed : 1f;
        if (_hasAttackSpeedParameter)
            _animator.SetFloat(AttackSpeedHash, speed);

        SetTrigger(entry.trigger);
    }

    private void SetTrigger(string trigger)
    {
        if (_networkAnimator != null)
            _networkAnimator.SetTrigger(trigger);
        else
            _animator.SetTrigger(trigger);
    }

    private void CacheFloatParameters()
    {
        if (_animator == null)
            return;

        AnimatorControllerParameter[] parameters = _animator.parameters;
        foreach (AnimatorControllerParameter parameter in parameters)
        {
            if (parameter.type != AnimatorControllerParameterType.Float)
                continue;

            if (parameter.nameHash == LocomotionHash)
                _hasLocomotionParameter = true;
            else if (parameter.nameHash == LocomotionSpeedHash)
                _hasLocomotionSpeedParameter = true;
            else if (parameter.nameHash == AttackSpeedHash)
                _hasAttackSpeedParameter = true;
        }
    }

    private AttackAnimationEntry FindEntry(ScriptableAttack attack)
    {
        if (attack == null || !_entriesByType.TryGetValue(attack.GetType(), out AttackAnimationEntry entry))
            return null;

        return entry;
    }
}

[System.Serializable]
public class AttackAnimationEntry
{
    public ScriptableAttack attack;
    public string trigger;
    public TriggerMoment moment;
    [Range(0.25f, 2f)] public float speed = 1f;
    public bool repeatWhileActive;
    [Range(0.25f, 5f)] public float repeatInterval = 2f;
    [Range(0f, 2f)] public float releaseTime = 0.8f;
}

public enum TriggerMoment
{
    OnStart,
    OnArrive,
    OnEnd
}
