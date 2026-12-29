using UnityEngine;

namespace ArenaSurvivor.Enemies
{
    public enum EnemyVariantType
    {
        Normal,
        Red,
        Blue,
        Green
    }

    public struct EnemyVariantModifiers
    {
        public EnemyVariantType Type;
        public float DamageMultiplier;
        public float SpeedMultiplier;
        public float HealthMultiplier;
        public Color SpriteTint;

        public static EnemyVariantModifiers Normal => new EnemyVariantModifiers
        {
            Type = EnemyVariantType.Normal,
            DamageMultiplier = 1f,
            SpeedMultiplier = 1f,
            HealthMultiplier = 1f,
            SpriteTint = Color.white
        };
    }
}
