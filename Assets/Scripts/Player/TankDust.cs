using UnityEngine;

namespace TankRemake
{

    /// Plays the driving-dust particle effect whenever the tank is moving.

    public class TankDust : MonoBehaviour
    {
        [Tooltip("The dust ParticleSystem (a child instance of the dust FX prefab).")]
        [SerializeField] private ParticleSystem dust;

        [Tooltip("Minimum speed (units/second) before dust starts emitting.")]
        [SerializeField] private float speedThreshold = 1.5f;

        private Vector3 _lastPosition;
        private bool _emitting;

        private void Start()
        {
            _lastPosition = transform.position;

            if (dust != null)
            {
                var emission = dust.emission;
                emission.enabled = false;
            }
        }

        private void Update()
        {
            if (dust == null)
                return;

            Vector3 delta = transform.position - _lastPosition;
            delta.y = 0f;
            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            _lastPosition = transform.position;

            bool shouldEmit = speed > speedThreshold;
            if (shouldEmit != _emitting)
            {
                _emitting = shouldEmit;
                var emission = dust.emission;
                emission.enabled = _emitting;
                if (_emitting) dust.Play();
            }
        }
    }
}
