using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using LordBreakerX.Stats;
using LordBreakerX.Utilities;
using System;


namespace LordBreakerX.Health
{
    /// <summary>
    /// Represents an object that has health and can take damage or be healed. 
    /// Invokes events when the health changes or when the object dies.
    /// </summary>
    /// 
    public class MonsterHealth : NetworkBehaviour, dealDamage
    {
        [SerializeField]
        private StatHolder _statHolder;

        [SerializeField]
        [Header("Events")]
        [Tooltip("Invoked whenever the health changes.")]
        private UnityEvent<HealthInfo> _onHealthChangedServerSide = new UnityEvent<HealthInfo>();

        [SerializeField]
        [Tooltip("Invoked whenever the health changes.")]
        private UnityEvent<HealthInfo> _onHealthChangedClientSide = new UnityEvent<HealthInfo>();

        [SerializeField]
        [Tooltip("Invoked when the health reaches zero or below.")]
        private UnityEvent _onDeathServerSide = new UnityEvent();

        [SerializeField]
        [Tooltip("Invoked when the health reaches zero or below.")]
        private UnityEvent _onDeathClientSide = new UnityEvent();

        [SerializeField] 
        private NetworkVariable<float> _currentHealth = new NetworkVariable<float>(100);

        [SerializeField] 
        private NetworkVariable<float> _maxHealth = new NetworkVariable<float>(100);

        [HideInInspector] public float numOfFireOnMonster;

        private Coroutine damageOverTimeCoroutineHolder;

        [SerializeField]
        private SkinnedMeshRenderer mat;

        public float CurrentHealth { get { return _currentHealth.Value; } }

        public float MaxHealth { get { return _maxHealth.Value; } }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _currentHealth.OnValueChanged += OnHealthChanged;
            _maxHealth.OnValueChanged += OnMaxHealthChanged;

            if (IsServer)
            {
                _maxHealth.Value = _statHolder.GetFloat("Health");
                _currentHealth.Value = MaxHealth;

                HealthInfo healthInfo = new HealthInfo(MaxHealth, CurrentHealth, 0, 0, null);
                _onHealthChangedServerSide.Invoke(healthInfo);
            }

            if (IsClient)
            {
                HealthInfo healthInfo = new HealthInfo(MaxHealth, CurrentHealth, 0, 0, null);
                _onHealthChangedClientSide.Invoke(healthInfo);
            }
        }

        private void OnMaxHealthChanged(float previousMaxHealth, float newMaxHealth)
        {
            if (IsClient)
            {
                HealthInfo healthInfo = new HealthInfo(newMaxHealth, CurrentHealth, 0, 0, null);
                _onHealthChangedClientSide.Invoke(healthInfo);
            }

            if (IsServer)
            {
                _currentHealth.Value = Mathf.Min(CurrentHealth, newMaxHealth);
            }
        }

        private void OnHealthChanged(float previousHealth, float newHealth)
        {
            if (IsClient)
            {
                HealthInfo healthInfo = new HealthInfo(MaxHealth, newHealth, previousHealth - newHealth, 0, null);
                _onHealthChangedClientSide.Invoke(healthInfo);

                Debug.Log($"P:{previousHealth}, N:{newHealth}");

                if (newHealth <= 0)
                {
                    _onDeathClientSide.Invoke();
                    GameStateManager.Instance.setNewState(GameStateManager.State.RoundWon);
                }
            }
        }

        public void dealDamage(float damageDealt, Color flashColor, GameObject damageOrigin)
        {
            if (IsServer)
            {
                _currentHealth.Value -= damageDealt;

                HealthInfo healthInfo = new HealthInfo(MaxHealth, CurrentHealth, damageDealt, 0, damageOrigin);

                _onHealthChangedServerSide.Invoke(healthInfo);


                if (_currentHealth.Value <= 0)
                {
                    if (GetComponentInParent<MonsterAttackAnimator>() != null)
                        ShowKaijuDeathClientRpc();
                    _onDeathServerSide.Invoke();
                    GameStateManager.Instance.setNewState(GameStateManager.State.RoundWon);
                    DespawnMonsterServerRpc();
                }
            }
        }

        [ServerRpc(RequireOwnership = false)]
        private void DespawnMonsterServerRpc()
        {
            NetworkObject.Despawn();
        }

        [ClientRpc]
        private void ShowKaijuDeathClientRpc()
        {
            GetComponentInParent<MonsterAttackAnimator>()?.ShowDeath();
        }

        private void Update()
        {
            if (numOfFireOnMonster > 0)
            {
                if(damageOverTimeCoroutineHolder != null)
                {
                    return;
                }
                damageOverTimeCoroutineHolder = StartCoroutine(damageOverTimeCoroutine(numOfFireOnMonster, 1));

            }
            else
            {
                stopDamageOverTime();
            }           
        }

        private IEnumerator damageOverTimeCoroutine(float damagePerTick, float burnInterval)
        {
            float elapsedTime = 0f;
            while(elapsedTime < burnInterval)
            {
                yield return new WaitForSeconds(1f);
                dealDamage(damagePerTick, Color.red, gameObject);
                //StartCoroutine(flashDamageColor(Color.red, 0.1f));
                elapsedTime += 1f;
            }

            damageOverTimeCoroutineHolder = null;
        }

        private void stopDamageOverTime()
        {
            if (damageOverTimeCoroutineHolder != null)
            {
                StopCoroutine(damageOverTimeCoroutineHolder);
                damageOverTimeCoroutineHolder = null;
            }
        }


        private IEnumerator flashDamageColor(Color flashColor, float flashTime) // flashes the color of hte object when it takes damage
        {
            Color baseMat = mat.materials[0].color;
            mat.materials[0].color = flashColor;
            yield return new WaitForSeconds(flashTime);
            mat.materials[0].color = baseMat;
        }

        public void increaseFireNumber()
        {
            numOfFireOnMonster += 10;
            
        }

        public void decreaseFireNumber()
        {
            numOfFireOnMonster -= 10;
        }
    }
}
