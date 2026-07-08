using UnityEngine;

namespace TankRemake
{

    public class CameraFollow : MonoBehaviour
    {
        [Tooltip("The tank (or any transform) to follow. Set at runtime when the local tank spawns.")]
        public Transform target;

        [Tooltip("Camera position relative to the target (angled top-down).")]
        public Vector3 offset = new Vector3(0f, 18f, -12f);

        [Tooltip("How quickly the camera catches up to the target.")]
        public float smooth = 8f;

        private void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 desiredPosition = target.position + offset;
            transform.position = Vector3.Lerp(transform.position, desiredPosition, smooth * Time.deltaTime);
            transform.LookAt(target);
        }

        public void SetTarget(Transform t)
        {
            target = t;
        }
    }
}
