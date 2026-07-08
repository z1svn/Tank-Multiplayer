using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{

    public class Bullet : NetworkBehaviour
    {
        [SerializeField] private float speed = 35f;
        [SerializeField] private float maxRange = 100f;
        [SerializeField] private float timeToLive = 3f;

        [Tooltip("Renderer whose color we tint to match the shooter's tank.")]
        [SerializeField] private Renderer bulletRenderer;

        [Tooltip("Local-only impact explosion (not networked).")]
        [SerializeField] private GameObject impactExplosionPrefab;


        private NetworkVariable<Color> TintColor =
            new NetworkVariable<Color>(Color.white, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private Vector3 _direction;
        private ulong _shooterClientId;
        private int _damage;
        private Vector3 _spawnPosition;
        private float _spawnTime;
        private Color _pendingTint = Color.white;

        public void Configure(Vector3 direction, ulong shooterClientId, int damage, Color tint)
        {
            _direction = direction.normalized;
            _shooterClientId = shooterClientId;
            _damage = damage;
            _pendingTint = tint;
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {

                TintColor.Value = _pendingTint;
                _spawnPosition = transform.position;
                _spawnTime = Time.time;
            }


            ApplyTint(TintColor.Value);
            TintColor.OnValueChanged += (_, next) => ApplyTint(next);
        }

        private void ApplyTint(Color color)
        {
            if (bulletRenderer == null)
                return;

            bulletRenderer.material.color = color;

            if (bulletRenderer.material.HasProperty("_EmissionColor"))
                bulletRenderer.material.SetColor("_EmissionColor", color);
        }

        private void Update()
        {

            if (!IsServer)
                return;

            transform.position += _direction * speed * Time.deltaTime;

            bool outOfRange = Vector3.Distance(_spawnPosition, transform.position) > maxRange;
            bool expired = Time.time - _spawnTime > timeToLive;
            if (outOfRange || expired)
                DespawnBullet();
        }


        private void OnTriggerEnter(Collider other)
        {
            if (!IsServer)
                return;

            if (other.GetComponentInParent<Bullet>() != null)
                return;

            TankHealth health = other.GetComponentInParent<TankHealth>();
            if (health != null)
            {

                if (health.OwnerClientId == _shooterClientId)
                    return;

                health.TakeDamage(_damage, _shooterClientId);
                ImpactRpc(transform.position);
                DespawnBullet();
                return;
            }


            if (other.isTrigger)
                return;

            if (other.gameObject.name.ToLower().Contains("ground") || other.gameObject.name.ToLower().Contains("floor"))
                return;
            ImpactRpc(transform.position);
            DespawnBullet();
        }

        private void DespawnBullet()
        {
            if (NetworkObject != null && NetworkObject.IsSpawned)
                NetworkObject.Despawn();
        }

        [Rpc(SendTo.Everyone)]
        private void ImpactRpc(Vector3 position)
        {
            if (impactExplosionPrefab != null)
                Instantiate(impactExplosionPrefab, position, Quaternion.identity);
        }
    }
}
