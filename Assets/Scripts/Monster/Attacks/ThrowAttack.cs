using LordBreakerX.AttackSystem;
using LordBreakerX.Utilities;
using UnityEngine;

[CreateAssetMenu(menuName = "Attacks/Throw Attack")]
public sealed class ThrowAttack : ScriptableAttack
{
    [SerializeField]
    [Range(0f, 100f)]
    private float _throwTargetChance = 50;

    [SerializeField]
    [Min(0f)]
    private float _maxThrowDistance = 100f;

    [SerializeField]
    private float _maxPickupDistance = 100f;

    private Transform _thrownTarget;

    private Transform _positionTarget;

    private bool _reachedObject = false;
    private bool _thrownedObject = false;

    private MonsterMovementController _monsterMovement;
    private MonsterAttackController _monsterAttack;

    public override bool CanUseAttack()
    {
        return base.CanUseAttack();
    }

    public override void OnAttackCreation()
    {
        _monsterMovement = Controller.GetComponent<MonsterMovementController>();
        _monsterAttack = Controller.GetComponent<MonsterAttackController>();
    }

    public override void OnAttackStarted()
    {
        base.OnAttackStarted();

        _reachedObject = false;
        _thrownedObject = false;

        if (Target != null && Probability.IsSuccessful(_throwTargetChance))
        {
            _thrownTarget = Target;
            _positionTarget = TargetUtility.GetRandomTarget<dealDamage>(Controller).TargetTransform;
        }
        else
        {
            _positionTarget = Target;
            _thrownTarget = TargetUtility.GetRandomTarget<dealDamage>(Controller).TargetTransform;
        }
    }

    public override void OnAttackUpdate()
    {
        Vector3 throwObjectPosition = _thrownTarget.position;
        Vector3 finalPosition = _positionTarget.position;

        if (_reachedObject)
        {
            if (_monsterMovement.ReachedDestination(finalPosition, _maxThrowDistance))
            {
                _monsterMovement.StopMovement();
                ThrowObject(throwObjectPosition, finalPosition);
            }
            else if (_thrownTarget != null)
            {
                _monsterMovement.ChangeDestination(finalPosition);
                _thrownTarget.position = _monsterAttack.ThrowPoint.position;
            }
        }
        else
        {
            _monsterMovement.ChangeDestination(throwObjectPosition);
            _reachedObject = _monsterMovement.ReachedDestination(throwObjectPosition, _maxPickupDistance);
        }
    }

    private void ThrowObject(Vector3 startPosition, Vector3 finalPosition)
    {
        Vector3 direction = finalPosition - startPosition;
        float distance = Vector3.Distance(startPosition, finalPosition);

        if (_thrownTarget != null)
        {
            Rigidbody rigidbody = _thrownTarget.GetComponent<Rigidbody>();
            rigidbody.AddForce(distance * rigidbody.mass * direction, ForceMode.Force);
        }

        _thrownedObject = true;
    }

    public override bool HasAttackFinished()
    {
        return base.HasAttackFinished() || ((_reachedObject && _thrownedObject) || _thrownTarget != null);
    }
}
