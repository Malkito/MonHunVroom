using LordBreakerX.AttackSystem;
using LordBreakerX.Stats;
using UnityEngine;

[CreateAssetMenu()]
public sealed class BlackholeAttack : ScriptableAttack
{
    [SerializeField]
    private BlackholeController _prefab;

    [SerializeField]
    private Vector3 _spawnOffset = Vector3.up;

    [SerializeField]
    private float _maxAttackDistance;

    private BlackholeController _currentBlackhole;
    private MonsterMovementController _monsterMovement;
    private MonsterAttackAnimator _attackAnimator;

    private bool _spawnedBlackhole = false;

    private float _attackDamage;

    private StatHolder _statHolder;

    public override void OnAttackCreation()
    {
        _monsterMovement = Controller.GetComponent<MonsterMovementController>();
        _attackAnimator = Controller.GetComponent<MonsterAttackAnimator>();
        _statHolder = Controller.GetComponent<StatHolder>();
    }

    public override void OnAttackStarted()
    {
        base.OnAttackStarted();

        _spawnedBlackhole = false;
        _currentBlackhole = null;

        _attackDamage = _statHolder.GetFloat("Blackhole-Damage");
    }

    public override void OnAttackStopped()
    {
        base.OnAttackStopped();

        _monsterMovement.StopMovement();
    }

    public override bool HasAttackFinished()
    {
        return base.HasAttackFinished() || _spawnedBlackhole;
    }

    public override bool CanUseAttack()
    {
        return base.CanUseAttack() && _currentBlackhole == null;
    }

    public override void OnAttackUpdate()
    {
        if (!_spawnedBlackhole)
        {
            Vector3 targetPosition = Target.GetPosition();
            _monsterMovement.ChangeDestination(targetPosition);

            if (_monsterMovement.ReachedDestination(targetPosition, _maxAttackDistance))
            {
                Vector3 position = Controller.transform.position + _spawnOffset;

                Vector3 direction = (position - targetPosition).normalized;
                if (_attackAnimator != null)
                {
                    _monsterMovement.StopMovement();
                    if (!_attackAnimator.ReadyToRelease(this, out position))
                        return;
                    direction = (targetPosition - position).normalized;
                }
                _currentBlackhole = _prefab.Clone(_attackDamage, position, direction);

                Controller.SpawnProjectile(_currentBlackhole.gameObject);
                _spawnedBlackhole = true;
            }
        }
    }
}
