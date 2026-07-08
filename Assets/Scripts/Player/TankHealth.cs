using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{

    /// Tracks a tank's health and handles its death (server-authoritative).

    public class TankHealth : NetworkBehaviour
    {
        [SerializeField] private int maxHealth = 100;

        [Tooltip("Local-only explosion played when the tank dies (not networked).")]
        [SerializeField] private GameObject deathExplosionPrefab;

        [Tooltip("Renderers/objects to hide when the tank dies (hull, turret...).")]
        [SerializeField] private GameObject[] visualsToHide;

        private NetworkVariable<int> Health =
            new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private bool _isDead;

        public NetworkVariable<int> HealthVar => Health;

        public int MaxHealth => maxHealth;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
                Health.Value = maxHealth;
        }

        public void TakeDamage(int amount, ulong attacker)
        {
            if (!IsServer || _isDead)
                return;

            Health.Value = Mathf.Max(0, Health.Value - amount);

            if (Health.Value <= 0)
            {
                _isDead = true;

                DieRpc();

                if (GameManager.Instance != null)
                    GameManager.Instance.OnTankEliminated(OwnerClientId);

                StartCoroutine(DespawnAfterDelay());
            }
        }

        private IEnumerator DespawnAfterDelay()
        {
            yield return new WaitForSeconds(0.1f);
            if (NetworkObject != null && NetworkObject.IsSpawned)
                NetworkObject.Despawn();
        }

        [Rpc(SendTo.Everyone)]
        private void DieRpc()
        {
            if (deathExplosionPrefab != null)
                Instantiate(deathExplosionPrefab, transform.position, Quaternion.identity);

            if (visualsToHide != null)
            {
                foreach (var go in visualsToHide)
                {
                    if (go != null)
                        go.SetActive(false);
                }
            }
        }
    }
}
