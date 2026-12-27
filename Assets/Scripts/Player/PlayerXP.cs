using UnityEngine;
using ArenaSurvivor.Core;

namespace ArenaSurvivor.Player
{
    public class PlayerXP : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private PlayerConfig playerConfig;
        [SerializeField] private GameBalanceConfig balanceConfig;

        public int CurrentLevel { get; private set; } = 1;
        public float CurrentXP { get; private set; }
        public float XPToNextLevel { get; private set; } = 20f;
        public int TotalOrbsCollected { get; private set; }

        public float PickupRadius => balanceConfig != null
            ? balanceConfig.xpPickupMagnetRadius
            : (playerConfig != null ? playerConfig.basePickupRadius : 1.6f);
        public float CollectDistance => playerConfig != null ? playerConfig.orbCollectDistance : 0.55f;

        public void ResetXP()
        {
            CurrentLevel = playerConfig != null ? Mathf.Max(1, playerConfig.startingLevel) : 1;
            CurrentXP = 0f;
            TotalOrbsCollected = 0;
            XPToNextLevel = EvaluateRequiredXP(CurrentLevel);

            GameEvents.RaiseXPChanged(CurrentXP, XPToNextLevel, CurrentLevel, TotalOrbsCollected);
        }

        public void AddXP(float amount)
        {
            if (amount <= 0f) return;

            float gainMult = balanceConfig != null ? Mathf.Clamp(balanceConfig.xpGainMultiplier, 0.2f, 3f) : 1f;
            TotalOrbsCollected++;
            CurrentXP += amount * gainMult;

            // Loop handles overflow when multiple magnetized orbs arrive at wave end
            int safety = 0;
            while (CurrentXP >= XPToNextLevel && safety < 20)
            {
                safety++;
                CurrentXP -= XPToNextLevel;
                CurrentLevel++;
                XPToNextLevel = EvaluateRequiredXP(CurrentLevel);

                if (playerConfig != null)
                {
                    VFXHelper.SpawnBurst(playerConfig.levelUpVfxPrefab, transform.position, new Color(0.35f, 1f, 0.7f, 1f));
                }

                GameEvents.RaiseXPChanged(CurrentXP, XPToNextLevel, CurrentLevel, TotalOrbsCollected);
                GameEvents.RaiseLevelUp(CurrentLevel);
            }

            GameEvents.RaiseXPChanged(CurrentXP, XPToNextLevel, CurrentLevel, TotalOrbsCollected);
        }

        private float EvaluateRequiredXP(int level)
        {
            return balanceConfig != null ? balanceConfig.GetXPRequiredForLevel(level) : 20f + (level - 1) * 15f;
        }
    }
}
