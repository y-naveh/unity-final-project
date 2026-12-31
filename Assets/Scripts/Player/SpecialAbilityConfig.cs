using UnityEngine;
using ArenaSurvivor.Weapons;

namespace ArenaSurvivor.Player
{
    [CreateAssetMenu(fileName = "SpecialAbilityConfig", menuName = "Arena Survivor/Special Ability Config", order = 7)]
    public class SpecialAbilityConfig : ScriptableObject
    {
        [Header("Unlock & Selection UI")]
        [Tooltip("Wave number cleared that unlocks the one-time Alien Mimicry ability choice.")]
        [Range(1, 20)] public int unlockAfterWave = 5;
        public string selectionHeader = "COPY ALIEN ABILITY";
        public string selectionSubtitle = "SAMPLING COMPLETE - CHOOSE 1 PASSIVE ABILITY (AUTO-CASTS)";

        [Header("Ability 1: Egg Bomb (Copied Bomber)")]
        public string eggBombTitle = "EGG BOMB";
        public string eggBombDescriptionFormat = "Copied Bomber tech. Auto-drops an allied explosive egg ({0:0} AoE dmg) every {1:0.0}s.";
        public Color eggBombAccentColor = new Color(0.28f, 0.94f, 0.98f, 1f);
        public Sprite eggBombIcon;
        public PlayerEggBomb eggBombPrefab;
        [Range(1f, 20f)] public float eggBombCooldown = 4.2f;
        [Range(0.3f, 3f)] public float eggBombFuseDuration = 1.4f;
        [Range(1f, 10f)] public float eggBombRadius = 3.0f;
        [Range(10f, 300f)] public float eggBombDamage = 60f;
        public Color eggBombAoeColor = new Color(0.18f, 0.88f, 1f, 0.34f);
        public Color eggBombSpriteTint = new Color(0.84f, 0.98f, 1f, 1f);

        [Header("Ability 2: Laser Beam (Copied Sniper)")]
        public string laserBeamTitle = "LASER BEAM";
        public string laserBeamDescriptionFormat = "Copied Sniper tech. Auto-fires a piercing cyan laser ({0:0} dmg) every {1:0.0}s.";
        public Color laserBeamAccentColor = new Color(0.34f, 0.82f, 1f, 1f);
        public Sprite laserBeamIcon;
        [Range(1f, 20f)] public float laserBeamCooldown = 5.0f;
        [Range(10f, 300f)] public float laserBeamDamage = 50f;
        [Range(0.15f, 2f)] public float laserBeamWidth = 0.46f;
        [Range(0.15f, 0.7f)] public float laserBeamCoreWidthFraction = 0.42f;
        [Range(0.08f, 1f)] public float laserBeamActiveDuration = 0.28f;
        [Range(10f, 80f)] public float laserBeamMaxLength = 55f;
        [Range(0f, 2f)] public float laserBeamOriginOffset = 0.55f;
        public Color laserBeamOuterColor = new Color(0.18f, 0.86f, 1f, 0.95f);
        public Color laserBeamCoreColor = Color.white;
        public LayerMask laserBeamTargetLayers = ~0;

        [Header("Ability 3: Shooter Orb (Copied Shooter)")]
        public string shooterOrbTitle = "SHOOTER ORB";
        public string shooterOrbDescriptionFormat = "Copied Shooter tech. Auto-fires a slow unlimited-range orb ({0:0} dmg) every {1:0.0}s.";
        public Color shooterOrbAccentColor = new Color(0.24f, 0.90f, 1f, 1f);
        public Sprite shooterOrbIcon;
        public Projectile shooterOrbPrefab;
        [Range(1f, 20f)] public float shooterOrbCooldown = 2.8f;
        [Range(5f, 200f)] public float shooterOrbDamage = 24f;
        [Range(3f, 14f)] public float shooterOrbSpeed = 7.0f;
        [Range(4f, 25f)] public float shooterOrbLifetime = 12.0f;
        [Range(0.2f, 1.5f)] public float shooterOrbScale = 0.60f;
        [Range(0f, 2f)] public float shooterOrbOriginOffset = 0.55f;
        public Color shooterOrbColor = new Color(0.36f, 0.96f, 1f, 1f);

        private void OnValidate()
        {
            unlockAfterWave = Mathf.Clamp(unlockAfterWave, 1, 20);
            eggBombCooldown = Mathf.Clamp(eggBombCooldown, 1f, 20f);
            eggBombFuseDuration = Mathf.Clamp(eggBombFuseDuration, 0.3f, 3f);
            eggBombRadius = Mathf.Clamp(eggBombRadius, 1f, 10f);
            eggBombDamage = Mathf.Clamp(eggBombDamage, 10f, 300f);

            laserBeamCooldown = Mathf.Clamp(laserBeamCooldown, 1f, 20f);
            laserBeamDamage = Mathf.Clamp(laserBeamDamage, 10f, 300f);
            laserBeamWidth = Mathf.Clamp(laserBeamWidth, 0.15f, 2f);
            laserBeamCoreWidthFraction = Mathf.Clamp(laserBeamCoreWidthFraction, 0.15f, 0.7f);
            laserBeamActiveDuration = Mathf.Clamp(laserBeamActiveDuration, 0.08f, 1f);
            laserBeamMaxLength = Mathf.Clamp(laserBeamMaxLength, 10f, 80f);
            laserBeamOriginOffset = Mathf.Clamp(laserBeamOriginOffset, 0f, 2f);

            shooterOrbCooldown = Mathf.Clamp(shooterOrbCooldown, 1f, 20f);
            shooterOrbDamage = Mathf.Clamp(shooterOrbDamage, 5f, 200f);
            shooterOrbSpeed = Mathf.Clamp(shooterOrbSpeed, 3f, 14f);
            shooterOrbLifetime = Mathf.Clamp(shooterOrbLifetime, 4f, 25f);
            shooterOrbScale = Mathf.Clamp(shooterOrbScale, 0.2f, 1.5f);
            shooterOrbOriginOffset = Mathf.Clamp(shooterOrbOriginOffset, 0f, 2f);
        }

        public float GetCooldown(SpecialAbilityType ability)
        {
            if (ability == SpecialAbilityType.EggBomb) return eggBombCooldown;
            if (ability == SpecialAbilityType.LaserBeam) return laserBeamCooldown;
            if (ability == SpecialAbilityType.ShooterOrb) return shooterOrbCooldown;
            return 0f;
        }

        public Sprite GetIcon(SpecialAbilityType ability)
        {
            if (ability == SpecialAbilityType.EggBomb) return eggBombIcon;
            if (ability == SpecialAbilityType.LaserBeam) return laserBeamIcon;
            if (ability == SpecialAbilityType.ShooterOrb) return shooterOrbIcon;
            return null;
        }

        public string GetTitle(SpecialAbilityType ability)
        {
            if (ability == SpecialAbilityType.EggBomb) return eggBombTitle;
            if (ability == SpecialAbilityType.LaserBeam) return laserBeamTitle;
            if (ability == SpecialAbilityType.ShooterOrb) return shooterOrbTitle;
            return string.Empty;
        }

        public string GetBadgeText(SpecialAbilityType ability)
        {
            return $"AUTO - CD {GetCooldown(ability):0.0}S";
        }

        public Color GetAccentColor(SpecialAbilityType ability)
        {
            if (ability == SpecialAbilityType.EggBomb) return eggBombAccentColor;
            if (ability == SpecialAbilityType.LaserBeam) return laserBeamAccentColor;
            if (ability == SpecialAbilityType.ShooterOrb) return shooterOrbAccentColor;
            return Color.cyan;
        }

        public string GetDescription(SpecialAbilityType ability)
        {
            if (ability == SpecialAbilityType.EggBomb)
            {
                return SafeFormat(eggBombDescriptionFormat, eggBombDamage, eggBombCooldown);
            }
            if (ability == SpecialAbilityType.LaserBeam)
            {
                return SafeFormat(laserBeamDescriptionFormat, laserBeamDamage, laserBeamCooldown);
            }
            if (ability == SpecialAbilityType.ShooterOrb)
            {
                return SafeFormat(shooterOrbDescriptionFormat, shooterOrbDamage, shooterOrbCooldown);
            }
            return string.Empty;
        }

        private static string SafeFormat(string format, params object[] args)
        {
            if (string.IsNullOrEmpty(format)) return string.Empty;
            try { return string.Format(format, args); }
            catch { return format; }
        }
    }
}
