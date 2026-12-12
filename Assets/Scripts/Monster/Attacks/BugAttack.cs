using LordBreakerX.AttackSystem;
using LordBreakerX.Stats;
using LordBreakerX.Utilities;
using UnityEngine;

[CreateAssetMenu(menuName = "Attacks/Bug Attack")]
public sealed class BugAttack : ScriptableAttack
{
    [SerializeField]
    [Min(0f)]
    private float _maxSpawnDistance = 30f;

    [Header("Sworm Properties")]
    [SerializeField]
    [Min(0)]
    private float _yOffset = 5;

    [SerializeField]
    [Min(0)]
    private float _spawnRadius = 5;

    [SerializeField]
    [Min(1)]
    private int _minSpawns = 1;

    [SerializeField]
    [Min(1)]
    private int _maxSpawns = 1;

    [Header("Random Target Properties")]
    [SerializeField]
    [Min(0)]
    private float _randomTargetChance = 40.0f;

    [SerializeField]
    [Min(0)]
    private float _targetRadius = 40;

    [SerializeField]
    [Min(1)]
    private int _swormLimit;

    [Header("Prefab Properties")]
    [SerializeField]
    private BugSworm _swormPrefab;

    private bool _spawnedSworms = false;

    private MonsterMovementController _monsterMovement;

    private StatHolder _statHolder;

    public override void OnAttackCreation()
    {
        _monsterMovement = Controller.GetComponent<MonsterMovementController>();
        _statHolder = Controller.GetComponent<StatHolder>();
    }

    public override void OnAttackStarted()
    {
        base.OnAttackStarted();
        _spawnedSworms = false;
    }

    public override bool HasAttackFinished()
    {
        return base.HasAttackFinished() || _spawnedSworms;
    }

    public override void OnAttackUpdate()
    {
        if (!_spawnedSworms)
        {
            Vector3 targetPosition = TargetPosition;
            _monsterMovement.ChangeDestination(targetPosition);

            if (_monsterMovement.ReachedDestination(targetPosition, _maxSpawnDistance))
            {
                SpawnSworms();
            }
        }
    }

    private void SpawnSworms()
    {
        if (!IsServer) return;

        int swormAmount = Mathf.Clamp(Random.Range(_minSpawns, _maxSpawns), 0, _swormLimit - BugSworm.TotalSworms);

        float damage = _statHolder.GetFloat("Bug-Damage");

        for (int i = 0; i < swormAmount; i++)
        {
            Vector3 spawnPosition = GetSpawnPosition();
            BugSworm sworm = null;

            if (Probability.IsSuccessful(_randomTargetChance))
            {
                Transform randomTarget = TargetUtility.GetRandomTarget<dealDamage>(Position, _targetRadius, Controller.IgnoredLayers).TargetTransform;
                sworm = BugSworm.SpawnSworm(_swormPrefab, damage, spawnPosition, randomTarget);
            }
            else
            {
                sworm = BugSworm.SpawnSworm(_swormPrefab, damage, spawnPosition, Target);
            }
            Controller.SpawnProjectile(sworm.gameObject);
        }

        _spawnedSworms = true;
    }

    private Vector3 GetSpawnPosition()
    {
        Vector3 position = Controller.transform.position + (Random.onUnitSphere * _spawnRadius);
        position.y += _yOffset;
        return position;
    }

    public override bool CanUseAttack()
    {
        return base.CanUseAttack() && BugSworm.TotalSworms < _swormLimit;
    }

}
