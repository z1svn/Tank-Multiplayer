using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{

 
    [RequireComponent(typeof(CharacterController))]
    public class TankMovement : NetworkBehaviour
    {
        [Header("Movement feel (carried over from the original tank)")]
        [SerializeField] private float maxSpeed = 13f;
        [SerializeField] private float acceleration = 100f;
        [SerializeField] private float braking = 7f;
        [SerializeField] private float rotationSpeed = 15f;
        [SerializeField] private float gravity = -80f;

        [Tooltip("Visual body that rotates to face the driving direction. Defaults to this transform.")]
        [SerializeField] private Transform hull;

        private CharacterController _controller;
        private TankInput _input;

        private Vector3 _planarVelocity;
        private float _verticalVelocity;

        public float CurrentPlanarSpeed => _planarVelocity.magnitude;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<TankInput>();
            if (hull == null)
                hull = transform;
        }

        private void Update()
        {
            if (!IsOwner)
                return;

            float dt = Time.deltaTime;

            Vector2 move = _input != null ? _input.MoveAxis : Vector2.zero;
            Vector3 desired = new Vector3(move.x, 0f, move.y);
            if (desired.sqrMagnitude > 1f)
                desired.Normalize();
            desired *= maxSpeed;

            float rate = (desired.sqrMagnitude > 0.001f) ? acceleration : braking * acceleration / maxSpeed;
            _planarVelocity = Vector3.MoveTowards(_planarVelocity, desired, rate * dt);

            if (_controller.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = -1f;
            else
                _verticalVelocity += gravity * dt;

            Vector3 motion = _planarVelocity;
            motion.y = _verticalVelocity;
            _controller.Move(motion * dt);

            if (_planarVelocity.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(_planarVelocity.normalized, Vector3.up);
                hull.rotation = Quaternion.Slerp(hull.rotation, target, rotationSpeed * dt);
            }
        }
    }
}
