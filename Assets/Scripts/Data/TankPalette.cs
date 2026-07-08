using UnityEngine;

namespace TankRemake
{

    [CreateAssetMenu(menuName = "TankRemake/Tank Palette", fileName = "TankPalette")]
    public class TankPalette : ScriptableObject
    {
        
        [System.Serializable]
        public class Entry
        {
            [Tooltip("Material applied to the tank hull + turret for this player slot.")]
            public Material tankMaterial;

            [Tooltip("Plain color used to tint this player's bullets so they match the tank.")]
            public Color tint = Color.white;
        }

        [Tooltip("One entry per player slot. Index 0 = first player, 1 = second, etc.")]
        public Entry[] entries;


        public Entry Get(int index)
        {
            if (entries == null || entries.Length == 0)
                return null;

            int clamped = Mathf.Clamp(index, 0, entries.Length - 1);
            return entries[clamped];
        }
    }
}
