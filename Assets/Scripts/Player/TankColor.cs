using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{

    /// Decides and applies which color this tank uses.
    public class TankColor : NetworkBehaviour
    {
        [Tooltip("Shared palette asset listing every player's material + tint.")]
        [SerializeField] private TankPalette palette;

        [Tooltip("The hull + turret renderers that should be recolored.")]
        [SerializeField] private Renderer[] coloredRenderers;

        public NetworkVariable<int> ColorIndex =
            new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public Color CurrentTint
        {
            get
            {
                var entry = palette != null ? palette.Get(ColorIndex.Value) : null;
                return entry != null ? entry.tint : Color.white;
            }
        }

        public override void OnNetworkSpawn()
        {
            ColorIndex.OnValueChanged += OnColorIndexChanged;
            ApplyColor();
        }

        public override void OnNetworkDespawn()
        {
            ColorIndex.OnValueChanged -= OnColorIndexChanged;
        }

        private void OnColorIndexChanged(int previous, int current)
        {
            ApplyColor();
        }

        private void ApplyColor()
        {
            if (palette == null || coloredRenderers == null)
                return;

            var entry = palette.Get(ColorIndex.Value);
            if (entry == null || entry.tankMaterial == null)
                return;

            foreach (var r in coloredRenderers)
            {
                if (r != null)
                    r.material = entry.tankMaterial;
            }
        }
    }
}
