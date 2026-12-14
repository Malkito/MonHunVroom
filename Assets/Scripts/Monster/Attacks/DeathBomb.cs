using LordBreakerX.AttackSystem;
using LordBreakerX.Attributes;
using LordBreakerX.Health;
using LordBreakerX.Stats;
using LordBreakerX.Utilities;
using UnityEngine;

[CreateAssetMenu(menuName = "Attacks/Death Bomb Attack")]
public sealed class DeathBomb : ScriptableAttack
{
    private float NO_EFFECT = 0;

    [SerializeField]
    [Min(0)]
    private float _explosionRadius;

    [SerializeField]
    [Range(0, 100)]
    private float _reachedTargetPercentage = 50;

    [SerializeField]
    private float _timeBeforeExplosion = 3;

    [SerializeField]
    [Header("Activation Requirements")]
    [Range(0, 100)]
    private float _healthPercentageThreshold = 25.0f;

    [Header("Forces")]
    [SerializeField]
    private float _maxForce;

    [Header("Damage")]
    [SerializeField]
    private float _maxDamage;

    [SerializeField]
    [Header("Tags")]
    [TagDropdown]
    private string _monsterTag = "Monster";

    [Header("Effects")]
    [SerializeField]
    private ParticleInstance _deathEffect;


    private MonsterHealth _health;
    private MonsterMovementController _movement;
    private MonsterAttackController _attack;

    private StatHolder _statHolder;

    private float _reachedDistance;

    private bool _attackComplete;

    private bool _exploding;

    private bool _startedExploding;

    private Timer _explodeTimer;

    public override void OnAttackCreation()
    {
        _movement = Controller.GetComponent<MonsterMovementController>();
        _attack = Controller.GetComponent<MonsterAttackController>();
        _statHolder = Controller.GetComponent<StatHolder>();
        _health = _movement.GetMonsterHealth();

        _explodeTimer = new Timer(_timeBeforeExplosion, Explode);
    }

    public override void OnAttackStarted()
    {
        base.OnAttackStarted();

        _attackComplete = false;
        _startedExploding = false;

        _reachedDistance = Percentage.MapToNumber(_reachedTargetPercentage, 0, _explosionRadius);
        _explodeTimer.Reset();

        _maxDamage = _statHolder.GetFloat("Bomb-Damage");

        Debug.Log("MD: " + _maxDamage);
    }

    public override void OnAttackStopped()
    {
        base.OnAttackStopped();

        _deathEffect.GetOrCreateInstance(Controller.transform).Stop();
    }

    public override void OnAttackUpdate()
    {
        if (_exploding) return;

        Vector3 targetPosition = Target.GetPosition();

        if (_startedExploding)
        {
            _movement.StopMovement();
            _movement.UpdateWalkAnimation(false);
            _explodeTimer.Update();
        }
        else if (_movement.ReachedDestination(targetPosition, _reachedDistance))
        {
            _deathEffect.GetOrCreateInstance(Controller.transform).Play();
            _startedExploding = true;
        }
        else
        {
            _movement.ChangeDestination(targetPosition);
            _movement.UpdateWalkAnimation(true);
        }
    }

    private void Explode()
    {
        _exploding = true;

        Vector3 startPosition = Position;

        Collider[] colliders = Physics.OverlapSphere(startPosition, _explosionRadius);

        foreach (Collider collider in colliders)
        {
            if (collider.CompareTag(_monsterTag)) continue;

            dealDamage damageable = collider.GetComponent<dealDamage>();

            float distance = Vector3.Distance(collider.transform.position, startPosition);
            float attackPercentage = Percentage.Create(distance, 0, _explosionRadius);
            attackPercentage = Percentage.Reverse(attackPercentage);

            if (collider.attachedRigidbody != null)
            {
                Vector3 direction = (collider.transform.position - startPosition).normalized;
                float force = Percentage.MapToNumber(attackPercentage, NO_EFFECT, _maxForce);
                collider.attachedRigidbody.AddForce(direction * force * collider.attachedRigidbody.mass, ForceMode.Force);
            }

            if (damageable != null)
            {
                float damage = Percentage.MapToNumber(attackPercentage, NO_EFFECT, _maxDamage);
                damageable.dealDamage(damage, Color.red, Controller.gameObject);
            }
        }

        _health.dealDamage(999999, Color.red, _health.gameObject);

        _attackComplete = true;
        _exploding = false;
    }

    public override bool HasAttackFinished()
    {
        return base.HasAttackFinished() || _attackComplete;
    }

    public override bool CanUseAttack()
    {
        float healthPercentage = Percentage.Create(_health.CurrentHealth, 0, _health.MaxHealth);
        return base.CanUseAttack() && healthPercentage <= _healthPercentageThreshold;
    }

}
