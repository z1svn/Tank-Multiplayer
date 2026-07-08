using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{

    /// Applies continuous damage to any tank that touches the lava (SERVER-AUTHORITATIVE).

    public class LavaDamage : MonoBehaviour
    {
        [Tooltip("Damage applied per tick.")]
        [SerializeField] private int damagePerTick = 15;

        [Tooltip("How often (in seconds) the damage is applied.")]
        [SerializeField] private float tickRate = 0.5f;

        private readonly Dictionary<TankHealth, float> _tankTimers = new Dictionary<TankHealth, float>();

        private void Update()
        {

            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
                return;


            List<TankHealth> keys = new List<TankHealth>(_tankTimers.Keys);
            for (int i = keys.Count - 1; i >= 0; i--)
            {
                var tank = keys[i];
                if (tank == null)
                {
                    _tankTimers.Remove(tank);
                    continue;
                }

                if (Time.time >= _tankTimers[tank])
                {

                    Debug.Log($"[LavaDamage] {tank.gameObject.name} is on lava and took {damagePerTick} damage!");
                    _tankTimers[tank] = Time.time + tickRate;
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
                return;

            TankHealth health = other.GetComponentInParent<TankHealth>();
            if (health != null && !_tankTimers.ContainsKey(health))
            {
                // Damage immediately on contact
                health.TakeDamage(damagePerTick, 9999UL);
                Debug.Log($"[LavaDamage] {health.gameObject.name} entered lava and took {damagePerTick} damage!");
                _tankTimers[health] = Time.time + tickRate;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
                return;

            TankHealth health = other.GetComponentInParent<TankHealth>();
            if (health != null)
            {
                _tankTimers.Remove(health);
            }
        }
    }
}