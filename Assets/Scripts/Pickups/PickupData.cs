using UnityEngine;

namespace ArenaSurvivor.Pickups
{
    public enum PickupType
    {
        XP,
        Health
    }

    /// <summary>
    /// Data-driven configuration for collectible arena pickups (XP crystals, Health repair crystals).
    /// </summary>
    [CreateAssetMenu(fileName = "PickupData", menuName = "Arena Survivor/Pickup Data", order = 6)]
    public class PickupData : ScriptableObject
    {
        [Header("Behavior")]
        public PickupType pickupType = PickupType.XP;
        [Min(1)] public int defaultAmount = 8;

        [Header("Visuals")]
        public Sprite sprite;
        public Color tintColor = Color.white;
        [Range(0.15f, 1.5f)] public float scale = 0.52f;
        [Tooltip("SpriteRenderer sorting order for this pickup type.")]
        public int sortingOrder = 6;
        [Tooltip("Whether to trigger the pickup ParticleSpawner burst on collection.")]
        public bool spawnCollectSparkle = true;
        public Color pickupSparkleColor = new Color(0.3f, 0.8f, 1f, 1f);

        private void OnValidate()
        {
            defaultAmount = Mathf.Max(1, defaultAmount);
            scale = Mathf.Clamp(scale, 0.15f, 1.5f);
        }
    }
}
