using LordBreakerX.Attributes;
using LordBreakerX.Utilities;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace LordBreakerX.AttackSystem
{
    public class AttackController : NetworkBehaviour
    {
        #region Variables

        [SerializeField]
        [Min(1)]
        private float _respawnAttackCooldown = 15;

        [SerializeField]
        private float _randomAttackRadius;

        [SerializeField]
        private ScriptableAttackTable _attackTable;

        [SerializeField]
        private LayerMask _ignoreLayers;

        [SerializeField]
        [TagDropdown]
        private string _mainStructureTag;

        private ScriptableAttack _activeAttack;

        private List<Transform> _attackablePlayers = new List<Transform>();

        private List<PlayerAttackCooldown> _playersInCooldown = new List<PlayerAttackCooldown>();

        private Transform _mainStructureTransform;

        #endregion

        #region Properties

        public float RandomAttackRadius => _randomAttackRadius;

        public bool IsAttacking => _activeAttack != null;

        public ScriptableAttack ActiveAttack => _activeAttack;

        public event System.Action<ScriptableAttack> AttackStarted;

        public event System.Action<ScriptableAttack> AttackStopped;

        public LayerMask IgnoredLayers => _ignoreLayers;

        public AttackTarget Target { get; private set; }

        public AttackTarget NextTarget { get; private set; }

        #endregion

        #region Adding Players

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                StartCoroutine(WaitForPlayers());
            }
        }

        private IEnumerator WaitForPlayers()
        {
            foreach (NetworkClient client in NetworkManager.Singleton.ConnectedClients.Values)
            {
                while(client.PlayerObject == null)
                {
                    yield return null;
                }

                _attackablePlayers.Add(client.PlayerObject.transform);
            }
        }
        #endregion

        #region Unity Callbacks

        private void Awake()
        {
            ScriptableAttackTable table = _attackTable.Clone(this);
            _attackTable = table;

            GameObject mainStructure = GameObject.FindGameObjectWithTag(_mainStructureTag);

            if (mainStructure != null)
            {
                _mainStructureTransform = mainStructure.transform;
            }
        }

        private void Update()
        {
            if (!IsServer) return;

            if (_activeAttack != null)
            {
                if (_activeAttack.HasAttackFinished())
                    StopAttack();
                else
                    _activeAttack.OnAttackUpdate();
            }

            if (_playersInCooldown.Count > 0)
            {
                _playersInCooldown.RemoveAll(CooldownFinishedPredicate);
            }
        }

        private void FixedUpdate()
        {
            if (_activeAttack == null || !IsServer) return;

            if (!_activeAttack.HasAttackFinished()) 
                _activeAttack.OnAttackFixedUpdate();
        }

        private void OnEnable()
        {
            playerRespawn.OnPlayerRespawn += OnPlayerRespawn;
        }

        private void OnDisable()
        {
            playerRespawn.OnPlayerRespawn -= OnPlayerRespawn;
        }

        #endregion

        #region Starting Attacks
        private void StartAttack(ScriptableAttack attack)
        {
            if (attack == null || IsAttacking || !IsServer) return;

            _activeAttack = attack;
            _activeAttack.OnAttackStarted();
            AttackStarted?.Invoke(_activeAttack);
        }

        public void StartRandomAttack()
        {
            ScriptableAttack randomAttack = _attackTable.GetRandomAttack();
            StartAttack(randomAttack);
        }

        public void StartEntryAttack(ScriptableAttack attack)
        {
            if (attack == null || IsAttacking || !IsServer) return;

            ScriptableAttack attackCloned = ScriptableAttack.Clone(attack, this);

            _activeAttack = attackCloned;
            _activeAttack.OnAttackStarted();
            AttackStarted?.Invoke(_activeAttack);
        }

        public void SetTarget(Transform target)
        {
            Target = new AttackTarget(target, transform.position);
        }

        public void UpdateTarget(float playerAttackChance = 70)
        {
            if (_attackablePlayers.Count > 0 && Probability.IsSuccessful(playerAttackChance))
            {
                int playerIndex = Random.Range(0, _attackablePlayers.Count);
                Transform playerTransform = _attackablePlayers[playerIndex];

                Target = new AttackTarget(playerTransform);
            }
            else if (_mainStructureTransform != null)
            {
                Target = new AttackTarget(_mainStructureTransform);
            }
            else
            {
                Target = TargetUtility.GetRandomTarget<dealDamage>(this);
            }
        }

        #endregion

        #region Stopping Attacks
        public void StopAttack()
        {
            if (_activeAttack == null || !IsServer) return;

            _activeAttack.OnAttackStopped();
            AttackStopped?.Invoke(_activeAttack);
            _activeAttack = null;
        }

        #endregion

        #region Spawning Projectiles
        public GameObject SpawnProjectile(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (!IsServer) return null;

            GameObject projectile = Instantiate(prefab, position, rotation);

            SpawnProjectile(projectile);

            return projectile;
        }

        public void SpawnProjectile(GameObject prefabInstance)
        {
            if (!IsServer) return;

            NetworkObject networkInstance = prefabInstance.GetComponent<NetworkObject>();

            if (networkInstance != null)
                networkInstance.Spawn();

#if UNITY_EDITOR
            else
                Debug.LogWarning("Projectile does not contain a network object so it can not be synced!");
#endif
        }
        #endregion


        #region Respawn Attack Inturuptions

        public bool HasAttackablePlayer()
        {
            return _attackablePlayers != null && _attackablePlayers.Count > 0;
        }

        private void OnPlayerRespawn(NetworkObject respawnedPlayer)
        {
            if (!IsServer) return;

            Transform playerTransform = respawnedPlayer.transform;
            PlayerAttackCooldown cooldown = (PlayerAttackCooldown)playerTransform;

            if (_attackablePlayers.Contains(playerTransform))
                _attackablePlayers.Remove(playerTransform);

            if (_playersInCooldown.Contains(cooldown))
                _playersInCooldown.Remove(cooldown);

            _playersInCooldown.Add(new PlayerAttackCooldown(playerTransform, _respawnAttackCooldown));

            if (IsAttacking && Target.TargetTransform == playerTransform)
            {
                StopAttack();
            }
        }

        private bool CooldownFinishedPredicate(PlayerAttackCooldown cooldown)
        {
            if (cooldown.UpdateCooldown())
            {
                if (!_attackablePlayers.Contains(cooldown.PlayerTransform))
                {
                    _attackablePlayers.Add(cooldown.PlayerTransform);
                }
                return true;
            }

            return false;
        }

        #endregion
    }
}


