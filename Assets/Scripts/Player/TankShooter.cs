using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{

    /// Handles firing 
    public class TankShooter : NetworkBehaviour
    {
        [SerializeField] private GameObject bulletPrefab;

        [Tooltip("Muzzle position the bullet spawns from (tip of the barrel).")]
        [SerializeField] private Transform firePoint;

        [Tooltip("Seconds between shots while the fire button is held.")]
        [SerializeField] private float fireRate = 0.3f;

        [SerializeField] private int bulletDamage = 35;

        [Tooltip("Optional local-only muzzle flash FX.")]
        [SerializeField] private GameObject muzzleFlashPrefab;

        private TankInput _input;
        private TankAiming _aiming;
        private TankColor _color;
        private float _nextFireTime;

        private void Awake()
        {
            _input = GetComponent<TankInput>();
            _aiming = GetComponent<TankAiming>();
            _color = GetComponent<TankColor>();
        }

        private void Update()
        {
            if (!IsOwner || _input == null)
                return;

            if (_input.FireHeld && Time.time >= _nextFireTime)
            {
                _nextFireTime = Time.time + fireRate;

                Vector3 origin = firePoint != null ? firePoint.position : transform.position;
                Vector3 direction = _aiming != null ? _aiming.FireDirection : transform.forward;

                FireRpc(origin, direction);
            }
        }

        [Rpc(SendTo.Server)]
        private void FireRpc(Vector3 origin, Vector3 direction)
        {
            if (bulletPrefab == null)
                return;

            GameObject bulletObj = Instantiate(bulletPrefab, origin, Quaternion.LookRotation(direction, Vector3.up));

            Color tint = _color != null ? _color.CurrentTint : Color.white;
            Bullet bullet = bulletObj.GetComponent<Bullet>();
            if (bullet != null)
                bullet.Configure(direction, OwnerClientId, bulletDamage, tint);

            NetworkObject netObj = bulletObj.GetComponent<NetworkObject>();
            netObj.Spawn(); 
            MuzzleRpc(origin);
        }

        [Rpc(SendTo.Everyone)]
        private void MuzzleRpc(Vector3 position)
        {
            if (muzzleFlashPrefab != null)
                Instantiate(muzzleFlashPrefab, position, Quaternion.identity);
        }
    }
}
