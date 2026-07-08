using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{

    public class LocalPlayerSetup : NetworkBehaviour
    {
        [Tooltip("The transform the camera should follow (usually the tank body). Defaults to this transform.")]
        [SerializeField] private Transform cameraTarget;

        public override void OnNetworkSpawn()
        {
            if (!IsOwner)
                return;

            if (cameraTarget == null)
                cameraTarget = transform;

            var cmCam = FindAnyObjectByType<Unity.Cinemachine.CinemachineCamera>();
            if (cmCam != null)
            {
                cmCam.Follow = cameraTarget;
                cmCam.LookAt = cameraTarget;

                var legacyFollow = FindAnyObjectByType<CameraFollow>();
                if (legacyFollow != null)
                    legacyFollow.enabled = false;
            }
            else
            {
                CameraFollow follow = FindAnyObjectByType<CameraFollow>();
                if (follow != null)
                    follow.SetTarget(cameraTarget);
            }

            GameHUD hud = FindAnyObjectByType<GameHUD>();
            TankHealth health = GetComponent<TankHealth>();
            if (hud != null && health != null)
                hud.Bind(health);

            ConnectUI connectUI = FindAnyObjectByType<ConnectUI>();
            if (connectUI != null)
                connectUI.gameObject.SetActive(false);
        }
    }
}
