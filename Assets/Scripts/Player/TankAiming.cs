using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{

    /// Rotates the tank's turret to aim at the mouse (owner-authoritative). Networking idea: the turret's facing is just ONE angle (yaw, in degrees). We store it in a NetworkVariable that the OWNER writes and EVERYONE reads.

    public class TankAiming : NetworkBehaviour
    {
        [Tooltip("The turret transform that rotates to aim.")]
        [SerializeField] private Transform turret;

        [Tooltip("How quickly non-owners smooth toward the networked aim angle.")]
        [SerializeField] private float remoteSmoothing = 15f;

        public NetworkVariable<float> TurretYaw =
            new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        private TankInput _input;

        private void Awake()
        {
            _input = GetComponent<TankInput>();
        }

        private void Update()
        {
            if (turret == null)
                return;

            if (IsOwner && _input != null)
            {
                if (_input.TryGetAimPoint(Camera.main, out Vector3 aimPoint))
                {
                    Vector3 toAim = aimPoint - turret.position;
                    toAim.y = 0f;
                    if (toAim.sqrMagnitude > 0.001f)
                    {
                        float yaw = Quaternion.LookRotation(toAim, Vector3.up).eulerAngles.y;
                        TurretYaw.Value = yaw;
                    }
                }
            }

            Quaternion targetRotation = Quaternion.Euler(0f, TurretYaw.Value, 0f);
            if (IsOwner)
                turret.rotation = targetRotation; 
            else
                turret.rotation = Quaternion.Slerp(turret.rotation, targetRotation, remoteSmoothing * Time.deltaTime);
        }

        public Vector3 FireDirection => turret != null ? turret.forward : transform.forward;
    }
}
