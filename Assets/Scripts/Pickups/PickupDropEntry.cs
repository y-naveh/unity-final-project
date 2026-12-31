using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvivor.Pickups
{
    [Serializable]
    public struct PickupDropEntry
    {
        [Tooltip("Pickup Prefab Variant to spawn (variant owns its own type, sprite, tint, scale, and default value).")]
        public Pickup prefabVariant;

        [Tooltip("Roll probability (0 to 1). Evaluated in order; 1.0 acts as the default fallback drop.")]
        [Range(0f, 1f)] public float dropChance;

        [Tooltip("When enabled, splits EnemyData.xpValue across EnemyData.xpOrbCount orbs.")]
        public bool scaleAmountFromEnemyXP;

        [Tooltip("Random scatter radius around the defeated enemy position.")]
        [Range(0f, 2f)] public float scatterRadius;
    }

    public static class PickupDropUtility
    {
        public static bool TryRollDrop(IReadOnlyList<PickupDropEntry> drops, out PickupDropEntry chosen)
        {
            if (drops != null && drops.Count > 0)
            {
                float roll = UnityEngine.Random.value;
                float cumulative = 0f;

                for (int i = 0; i < drops.Count; i++)
                {
                    PickupDropEntry entry = drops[i];
                    if (entry.prefabVariant == null || entry.dropChance <= 0f) continue;

                    cumulative += entry.dropChance;
                    if (roll < cumulative)
                    {
                        chosen = entry;
                        return true;
                    }
                }
            }

            chosen = default;
            return false;
        }
    }
}
