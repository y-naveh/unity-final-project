using UnityEngine;

namespace ArenaSurvivor.Weapons
{
    [CreateAssetMenu(fileName = "WeaponData", menuName = "Arena Survivor/Weapon Data", order = 2)]
    public class WeaponData : ScriptableObject
    {
        [Header("Identity & Visuals")]
        public string weaponName = "Scatter Blaster";
        public Sprite weaponSprite;
        public Color weaponTint = Color.white;
        [Range(0.2f, 2f)] public float weaponScale = 0.92f;
        public WeaponController weaponPrefab;

        [Header("Combat Stats")]
        [Range(5f, 200f)] public float baseDamage = 34f;
        [Range(1.5f, 15f)] public float range = 4.4f;
        [Range(0.2f, 10f)] public float fireRate = 1.45f;
        [Range(180f, 1440f)] public float aimTurnSpeed = 720f;

        [Header("Projectile Settings")]
        public Projectile projectilePrefab;
        [Range(5f, 45f)] public float projectileSpeed = 20f;
        [Range(0.2f, 5f)] public float projectileRangeBuffer = 1.1f;
        [Range(0.1f, 1.5f)] public float projectileScale = 0.62f;
        public Color projectileColor = Color.white;
        [Range(0.1f, 1.5f)] public float muzzleOffset = 0.48f;

        [Header("Hit-Slow")]
        public bool overrideEnemyHitSlow = true;
        [Range(0f, 1f)] public float hitSlowMultiplier = 0.15f;
        [Range(0.02f, 0.5f)] public float hitSlowDuration = 0.1f;

        [Header("Recoil & VFX")]
        [Range(0f, 0.5f)] public float recoilDistance = 0.18f;
        [Range(4f, 35f)] public float recoilRecoverySpeed = 14f;
        public GameObject muzzleFlashVfxPrefab;
    }
}
