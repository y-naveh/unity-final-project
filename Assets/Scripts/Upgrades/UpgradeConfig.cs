using UnityEngine;

namespace ArenaSurvivor.Upgrades
{
    [CreateAssetMenu(fileName = "UpgradeConfig", menuName = "Arena Survivor/Upgrade Config", order = 5)]
    public class UpgradeConfig : ScriptableObject
    {
        [Header("Option 1: Move Speed")]
        public string moveSpeedTitle = "+MOVE SPEED";
        public string moveSpeedDescriptionFormat = "Increase robot movement speed by +{0:0.0}.";
        [Tooltip("Movement speed added per pick (capped by PlayerConfig.maxMoveSpeed).")]
        [Range(0.2f, 5f)] public float moveSpeedUpgradeAmount = 0.8f;
        public Color moveSpeedAccentColor = new Color(0.42f, 0.86f, 1f, 1f);

        [Header("Option 2: Max HP")]
        public string maxHpTitle = "+MAX HP";
        public string maxHpDescriptionFormat = "Gain +{0:0} Max HP and heal by {0:0} HP.";
        [Range(5f, 150f)] public float maxHpBonus = 25f;
        public bool healByAddedAmount = true;
        public Color maxHpAccentColor = new Color(0.32f, 0.92f, 0.48f, 1f);

        [Header("Option 3: HP Regen")]
        public string hpRegenTitle = "+HP REGEN";
        public string hpRegenDescriptionFormat = "Regenerate +{0:0.0} HP every second during combat.";
        [Tooltip("Passive HP regenerated per second gained per pick.")]
        [Range(0.2f, 10f)] public float hpRegenUpgradeAmount = 1.2f;
        public Color hpRegenAccentColor = new Color(1f, 0.46f, 0.68f, 1f);

        [Header("Option 4: Damage")]
        public string damageTitle = "+DAMAGE";
        public string damageDescriptionFormat = "Boost all weapons by +{0:0} flat damage and +{1:0}% total damage.";
        [Range(0f, 50f)] public float damageBonusFlat = 6f;
        [Range(0f, 100f)] public float damageBonusPercent = 15f;
        public Color damageAccentColor = new Color(1f, 0.36f, 0.36f, 1f);

        [Header("Option 5: Fire Rate & Tiered Weapon Unlock")]
        [Tooltip("Number of Fire Rate picks needed to mount +1 weapon and reset bonus Fire Rate (X).")]
        [Range(1, 8)] public int fireRateUpgradesPerWeapon = 3;
        [Tooltip("Maximum number of weapons mounted on the player (Y).")]
        [Range(1, 8)] public int maxWeapons = 4;
        [Tooltip("Fire Rate bonus per pick as a fraction (e.g., 0.20 = +20%).")]
        [Range(0.05f, 1f)] public float fireRateUpgradePercent = 0.2f;
        public string fireRateTitle = "+FIRE RATE";
        public string weaponUnlockTitle = "+1 WEAPON";
        public string weaponUnlockDescription = "Adds 1 Gun (Resets Fire Rate)";
        public Color fireRateAccentColor = new Color(0.68f, 0.56f, 1f, 1f);
        public Color weaponUnlockAccentColor = new Color(1f, 0.78f, 0.22f, 1f);

        [Header("Upgrade Card Icons")]
        public Sprite moveSpeedIcon;
        public Sprite maxHpIcon;
        public Sprite hpRegenIcon;
        public Sprite damageIcon;
        public Sprite fireRateIcon;
        public Sprite extraWeaponIcon;
    }
}
