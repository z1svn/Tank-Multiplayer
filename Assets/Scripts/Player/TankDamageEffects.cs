using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{
    public class TankDamageEffects : NetworkBehaviour
    {
        private TankHealth _health;
        private List<Renderer> _renderers = new List<Renderer>();
        private MaterialPropertyBlock _mpb;
        private Coroutine _flashCoroutine;

        [Tooltip("How long the flash effect lasts in seconds.")]
        [SerializeField] private float flashDuration = 0.15f;

        // Caches the property ID for fast GPU performance
        private static readonly int TransitionProp = Shader.PropertyToID("_Transition");

        private void Awake()
        {
            _health = GetComponent<TankHealth>();
            _mpb = new MaterialPropertyBlock();

            // Find all renderers on the tank (ignoring particle systems)
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r != null && r is not ParticleSystemRenderer)
                {
                    _renderers.Add(r);
                }
            }
        }

        public override void OnNetworkSpawn()
        {
            if (_health != null) _health.HealthVar.OnValueChanged += OnHealthChanged;
        }

        public override void OnNetworkDespawn()
        {
            if (_health != null) _health.HealthVar.OnValueChanged -= OnHealthChanged;
        }

        private void OnHealthChanged(int previous, int current)
        {
            // If tank took damage and is alive, trigger the flash
            if (current < previous && current > 0)
            {
                if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
                _flashCoroutine = StartCoroutine(FlashRoutine());
            }
        }

        private IEnumerator FlashRoutine()
        {
            // 1. Turn the transition flash ON (Uses the shader's default white color)
            SetTransitionValue(1f);

            yield return new WaitForSeconds(flashDuration);

            // 2. Turn the transition flash OFF (Back to normal texture)
            SetTransitionValue(0f);

            _flashCoroutine = null;
        }

        // Helper helper function to update all tank parts cleanly
        private void SetTransitionValue(float value)
        {
            foreach (var r in _renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetFloat(TransitionProp, value);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}