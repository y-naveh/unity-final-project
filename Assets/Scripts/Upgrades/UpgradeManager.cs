using System.Collections.Generic;
using UnityEngine;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;
using ArenaSurvivor.Player;

namespace ArenaSurvivor.Upgrades
{
    public class UpgradeManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private UpgradeConfig upgradeConfig;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private WeaponOrbitController weaponOrbitController;
        [SerializeField] private PlayerHealth playerHealth;

        private readonly List<UpgradeOption> currentOptions = new List<UpgradeOption>(5);

        private int pendingUpgrades;
        private int pendingWaveRewards;
        private int latestLevelReached = 1;
        private int rewardWaveNumber;
        private string rewardWaveHeader;
        private bool isAwaitingChoice;

        public int PendingUpgradeCount => pendingUpgrades + (isAwaitingChoice ? 1 : 0);
        public bool HasPendingOrActiveUpgrades => PendingUpgradeCount > 0;

        public void ClearUpgradeQueue()
        {
            pendingUpgrades = 0;
            pendingWaveRewards = 0;
            latestLevelReached = 1;
            rewardWaveNumber = 0;
            rewardWaveHeader = string.Empty;
            currentOptions.Clear();
            isAwaitingChoice = false;
        }

        public void EnqueueLevelUpUpgrade(int newLevel)
        {
            pendingUpgrades++;
            latestLevelReached = Mathf.Max(1, newLevel);
        }

        // Wave rewards never touch PlayerXP so the player keeps their current XP bar progress
        public void EnqueueWaveUpgrades(int completedWave, int count, string headerTitle)
        {
            if (count <= 0) return;

            pendingUpgrades += count;
            pendingWaveRewards += count;
            rewardWaveNumber = completedWave;
            rewardWaveHeader = headerTitle;
        }

        public bool TryPresentNextQueuedUpgrade()
        {
            if (isAwaitingChoice) return true;
            if (pendingUpgrades <= 0) return false;

            isAwaitingChoice = true;
            pendingUpgrades--;

            bool isWaveReward = pendingWaveRewards > 0 && pendingUpgrades < pendingWaveRewards;
            BuildHeaderAndSubtitle(isWaveReward, out string header, out string subtitle);

            BuildCurrentOptions();
            GameEvents.RaiseUpgradeOptionsPresented(new List<UpgradeOption>(currentOptions), header, subtitle, isWaveReward);
            return true;
        }

        private void BuildHeaderAndSubtitle(bool isWaveReward, out string header, out string subtitle)
        {
            if (isWaveReward)
            {
                pendingWaveRewards--;
                header = string.IsNullOrEmpty(rewardWaveHeader) ? $"WAVE {rewardWaveNumber} CLEARED!" : rewardWaveHeader;
                subtitle = "Wave Reward (XP Kept)  |  Pick [1]-[5]";
            }
            else
            {
                header = $"LEVEL {latestLevelReached} UP!";
                subtitle = "Choose an upgrade ([1] [2] [3] [4] [5])";
            }

            if (pendingUpgrades > 0)
            {
                string moreText = pendingUpgrades == 1 ? "1 more queued" : $"{pendingUpgrades} more queued";
                subtitle = $"{subtitle}  |  {moreText}";
            }
        }

        public void SelectUpgrade(int index)
        {
            if (!isAwaitingChoice || index < 0 || index >= currentOptions.Count) return;

            UpgradeOption chosen = currentOptions[index];
            isAwaitingChoice = false;
            ApplyUpgrade(chosen);

            if (AudioManager.Instance != null) AudioManager.Instance.PlayUpgradeSelect();
            if (GameManager.Instance != null) GameManager.Instance.CompleteUpgradeSelection();
        }

        private void BuildCurrentOptions()
        {
            currentOptions.Clear();
            currentOptions.Add(BuildMoveSpeedOption());
            currentOptions.Add(BuildMaxHpOption());
            currentOptions.Add(BuildHpRegenOption());
            currentOptions.Add(BuildDamageOption());
            currentOptions.Add(BuildFireRateOption());
        }

        private UpgradeOption BuildMoveSpeedOption()
        {
            float bonus = upgradeConfig != null ? upgradeConfig.moveSpeedUpgradeAmount : 0.8f;
            string title = upgradeConfig != null ? upgradeConfig.moveSpeedTitle : "+MOVE SPEED";
            string format = upgradeConfig != null ? upgradeConfig.moveSpeedDescriptionFormat : "Increase movement speed by +{0:0.0}.";
            Color accent = upgradeConfig != null ? upgradeConfig.moveSpeedAccentColor : new Color(0.42f, 0.86f, 1f, 1f);
            return new UpgradeOption(UpgradeType.MoveSpeed, title, SafeFormat(format, bonus), $"+{bonus:0.0} SPEED", accent);
        }

        private UpgradeOption BuildMaxHpOption()
        {
            float hpBonus = upgradeConfig != null ? upgradeConfig.maxHpBonus : 25f;
            string title = upgradeConfig != null ? upgradeConfig.maxHpTitle : "+MAX HP";
            string format = upgradeConfig != null ? upgradeConfig.maxHpDescriptionFormat : "+{0:0} Max HP and heal by {0:0}.";
            Color accent = upgradeConfig != null ? upgradeConfig.maxHpAccentColor : new Color(0.32f, 0.92f, 0.48f, 1f);
            return new UpgradeOption(UpgradeType.MaxHP, title, SafeFormat(format, hpBonus), $"+{hpBonus:0} HP & HEAL", accent);
        }

        private UpgradeOption BuildHpRegenOption()
        {
            float regenBonus = upgradeConfig != null ? upgradeConfig.hpRegenUpgradeAmount : 1.2f;
            string title = upgradeConfig != null ? upgradeConfig.hpRegenTitle : "+HP REGEN";
            string format = upgradeConfig != null ? upgradeConfig.hpRegenDescriptionFormat : "Regenerate +{0:0.0} HP every second.";
            Color accent = upgradeConfig != null ? upgradeConfig.hpRegenAccentColor : new Color(1f, 0.46f, 0.68f, 1f);
            return new UpgradeOption(UpgradeType.HPRegen, title, SafeFormat(format, regenBonus), $"+{regenBonus:0.0} HP/SEC", accent);
        }

        private UpgradeOption BuildDamageOption()
        {
            float flat = upgradeConfig != null ? upgradeConfig.damageBonusFlat : 6f;
            float pct = upgradeConfig != null ? upgradeConfig.damageBonusPercent : 15f;
            string title = upgradeConfig != null ? upgradeConfig.damageTitle : "+DAMAGE";
            string format = upgradeConfig != null ? upgradeConfig.damageDescriptionFormat : "+{0:0} flat & +{1:0}% Weapon Damage.";
            Color accent = upgradeConfig != null ? upgradeConfig.damageAccentColor : new Color(1f, 0.36f, 0.36f, 1f);
            return new UpgradeOption(UpgradeType.Damage, title, SafeFormat(format, flat, pct), $"+{flat:0} DMG / +{pct:0}%", accent);
        }

        private UpgradeOption BuildFireRateOption()
        {
            float pctDisplay = (upgradeConfig != null ? upgradeConfig.fireRateUpgradePercent : 0.2f) * 100f;
            Color rateAccent = upgradeConfig != null ? upgradeConfig.fireRateAccentColor : new Color(0.68f, 0.56f, 1f, 1f);
            string rateTitle = upgradeConfig != null ? upgradeConfig.fireRateTitle : "+FIRE RATE";

            if (weaponOrbitController == null || !weaponOrbitController.CanAddWeapon)
            {
                int maxGuns = weaponOrbitController != null ? weaponOrbitController.MaxWeapons : 4;
                return new UpgradeOption(
                    UpgradeType.FireRate,
                    rateTitle,
                    $"+{pctDisplay:0}% Fire Rate (Max Guns)",
                    $"MAX GUNS ({maxGuns}/{maxGuns})",
                    rateAccent
                );
            }

            int picksNeeded = weaponOrbitController.FireRateUpgradesPerWeapon;
            int nextPick = weaponOrbitController.FireRatePicksInCurrentTier + 1;

            if (weaponOrbitController.IsNextFireRatePickWeaponUnlock)
            {
                string unlockTitle = upgradeConfig != null ? upgradeConfig.weaponUnlockTitle : "+1 WEAPON";
                string unlockDesc = upgradeConfig != null ? upgradeConfig.weaponUnlockDescription : "Adds 1 Gun (Resets Fire Rate)";
                Color unlockAccent = upgradeConfig != null ? upgradeConfig.weaponUnlockAccentColor : new Color(1f, 0.78f, 0.22f, 1f);
                string badge = $"GUNS {weaponOrbitController.CurrentWeaponCount}/{weaponOrbitController.MaxWeapons} -> {weaponOrbitController.CurrentWeaponCount + 1}/{weaponOrbitController.MaxWeapons}";
                return new UpgradeOption(UpgradeType.FireRate, unlockTitle, unlockDesc, badge, unlockAccent);
            }

            return new UpgradeOption(
                UpgradeType.FireRate,
                rateTitle,
                $"+{pctDisplay:0}% Fire Rate  (Next Gun: {nextPick}/{picksNeeded})",
                $"NEXT GUN: {nextPick}/{picksNeeded}",
                rateAccent
            );
        }

        private void ApplyUpgrade(UpgradeOption option)
        {
            if (option == null) return;

            if (option.Type == UpgradeType.MoveSpeed) ApplyMoveSpeedUpgrade();
            else if (option.Type == UpgradeType.MaxHP) ApplyMaxHpUpgrade();
            else if (option.Type == UpgradeType.HPRegen) ApplyHpRegenUpgrade();
            else if (option.Type == UpgradeType.Damage) ApplyDamageUpgrade();
            else if (option.Type == UpgradeType.FireRate) ApplyFireRateUpgrade();
        }

        private void ApplyMoveSpeedUpgrade()
        {
            if (playerController == null) return;
            float bonus = upgradeConfig != null ? upgradeConfig.moveSpeedUpgradeAmount : 0.8f;
            playerController.ApplyMoveSpeedUpgrade(bonus);
        }

        private void ApplyMaxHpUpgrade()
        {
            if (playerHealth == null) return;
            float bonus = upgradeConfig != null ? upgradeConfig.maxHpBonus : 25f;
            bool heal = upgradeConfig == null || upgradeConfig.healByAddedAmount;
            playerHealth.IncreaseMaxHealth(bonus, heal);
        }

        private void ApplyHpRegenUpgrade()
        {
            if (playerHealth == null) return;
            float regenBonus = upgradeConfig != null ? upgradeConfig.hpRegenUpgradeAmount : 1.2f;
            playerHealth.AddHPRegen(regenBonus);
        }

        private void ApplyDamageUpgrade()
        {
            if (weaponOrbitController == null) return;
            float flat = upgradeConfig != null ? upgradeConfig.damageBonusFlat : 6f;
            float pct = upgradeConfig != null ? upgradeConfig.damageBonusPercent : 15f;
            weaponOrbitController.ApplyDamageUpgrade(flat, pct);
        }

        private void ApplyFireRateUpgrade()
        {
            if (weaponOrbitController == null) return;
            float rateFraction = upgradeConfig != null ? upgradeConfig.fireRateUpgradePercent : 0.2f;
            weaponOrbitController.ApplyTieredFireRateUpgrade(rateFraction);
        }

        private static string SafeFormat(string format, params object[] args)
        {
            if (string.IsNullOrEmpty(format)) return string.Empty;
            try { return string.Format(format, args); }
            catch { return format; }
        }
    }
}
