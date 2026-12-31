using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ArenaSurvivor.Core;
using ArenaSurvivor.Player;
using ArenaSurvivor.Waves;

namespace ArenaSurvivor.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("Root Panel")]
        [SerializeField] private GameObject panelRoot;

        [Header("Health Bar")]
        [SerializeField] private Image hpFillImage;
        [SerializeField] private TextMeshProUGUI hpValueText;
        [SerializeField] private Color hpBarColor = new Color(0.90f, 0.18f, 0.22f, 1f);

        [Header("XP Progress")]
        [SerializeField] private Image xpFillImage;
        [SerializeField] private TextMeshProUGUI xpValueText;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private Color xpBarColor = new Color(0.16f, 0.72f, 0.32f, 1f);

        [Header("Wave & Weapons")]
        [SerializeField] private TextMeshProUGUI waveNumberText;
        [SerializeField] private TextMeshProUGUI waveStatusText;
        [SerializeField] private TextMeshProUGUI weaponCountText;

        [Header("Wave Banner")]
        [SerializeField] private CanvasGroup bannerCanvasGroup;
        [SerializeField] private Image bannerBackgroundImage;
        [SerializeField] private TextMeshProUGUI bannerText;
        [SerializeField] private WaveSystemConfig waveConfig;

        [Header("Special Ability Slot (Unlocked After Wave 5)")]
        [SerializeField] private GameObject abilitySlotRoot;
        [SerializeField] private Image abilityIconImage;
        [SerializeField] private Image abilityCooldownOverlay;
        [SerializeField] private TextMeshProUGUI abilityCooldownText;
        [SerializeField] private TextMeshProUGUI abilityNameText;
        [SerializeField] private SpecialAbilityConfig abilityConfig;
        [SerializeField] private Color abilityReadyColor = new Color(0.36f, 0.96f, 1f, 1f);
        [SerializeField] private Color abilityCooldownColor = new Color(0.72f, 0.80f, 0.90f, 1f);

        [Header("Colors & Timings")]
        [SerializeField] private Color normalTimerColor = Color.white;
        [SerializeField] private Color endRushTimerColor = new Color(1f, 0.34f, 0.34f, 1f);
        [SerializeField] private Color challengeCounterColor = new Color(1f, 0.82f, 0.25f, 1f);
        [SerializeField] private Color standardBannerColor = new Color(0.14f, 0.24f, 0.42f, 0.9f);
        [SerializeField] private Color challengeBannerColor = new Color(0.68f, 0.14f, 0.18f, 0.94f);
        [Range(0.5f, 6f)] [SerializeField] private float bannerHoldDuration = 2.4f;

        private float bannerTimer;

        private void Awake()
        {
            if (hpFillImage != null) hpFillImage.color = hpBarColor;
            if (xpFillImage != null) xpFillImage.color = xpBarColor;
            if (bannerCanvasGroup != null) bannerCanvasGroup.alpha = 0f;
            if (abilitySlotRoot != null) abilitySlotRoot.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnHealthChanged += HandleHealthChanged;
            GameEvents.OnXPChanged += HandleXPChanged;
            GameEvents.OnWeaponCountChanged += HandleWeaponCountChanged;
            GameEvents.OnWaveStarted += HandleWaveStarted;
            GameEvents.OnWaveTimerUpdated += HandleWaveTimerUpdated;
            GameEvents.OnChallengeEnemiesUpdated += HandleChallengeEnemiesUpdated;
            GameEvents.OnSpecialAbilityChanged += HandleSpecialAbilityChanged;
            GameEvents.OnSpecialAbilityCooldownUpdated += HandleSpecialAbilityCooldownUpdated;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnHealthChanged -= HandleHealthChanged;
            GameEvents.OnXPChanged -= HandleXPChanged;
            GameEvents.OnWeaponCountChanged -= HandleWeaponCountChanged;
            GameEvents.OnWaveStarted -= HandleWaveStarted;
            GameEvents.OnWaveTimerUpdated -= HandleWaveTimerUpdated;
            GameEvents.OnChallengeEnemiesUpdated -= HandleChallengeEnemiesUpdated;
            GameEvents.OnSpecialAbilityChanged -= HandleSpecialAbilityChanged;
            GameEvents.OnSpecialAbilityCooldownUpdated -= HandleSpecialAbilityCooldownUpdated;
        }

        private void Update()
        {
            if (bannerCanvasGroup != null && bannerTimer > 0f)
            {
                bannerTimer -= Time.unscaledDeltaTime;
                bannerCanvasGroup.alpha = bannerTimer > 0.45f ? 1f : Mathf.Clamp01(bannerTimer / 0.45f);
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            bool showHud = state == GameState.Playing || state == GameState.Paused || state == GameState.LevelUp || state == GameState.PlayerDying;
            if (panelRoot != null) panelRoot.SetActive(showHud);

            if (!showHud)
            {
                bannerTimer = 0f;
                if (bannerCanvasGroup != null) bannerCanvasGroup.alpha = 0f;
            }
        }

        private void HandleHealthChanged(float currentHp, float maxHp)
        {
            float ratio = maxHp > 0f ? Mathf.Clamp01(currentHp / maxHp) : 0f;
            if (hpFillImage != null)
            {
                hpFillImage.color = hpBarColor;
                hpFillImage.fillAmount = ratio;
            }

            if (hpValueText != null)
            {
                int cur = Mathf.Max(0, Mathf.CeilToInt(currentHp));
                int max = Mathf.Max(1, Mathf.CeilToInt(maxHp));
                hpValueText.text = $"{cur} / {max}";
            }
        }

        private void HandleXPChanged(float currentXp, float requiredXp, int level, int totalOrbsCollected)
        {
            float ratio = requiredXp > 0f ? Mathf.Clamp01(currentXp / requiredXp) : 0f;
            int cur = Mathf.Max(0, Mathf.FloorToInt(currentXp));
            int req = Mathf.Max(1, Mathf.CeilToInt(requiredXp));

            if (xpFillImage != null)
            {
                xpFillImage.color = xpBarColor;
                xpFillImage.fillAmount = ratio;
            }
            if (xpValueText != null) xpValueText.text = $"{cur} / {req}";
            if (levelText != null) levelText.text = $"LV.{level}";
        }

        private void HandleWeaponCountChanged(int currentCount, int maxCount)
        {
            if (weaponCountText != null) weaponCountText.text = $"WEAPONS: {currentCount} / {maxCount}";
        }

        private void HandleWaveStarted(int waveNumber, bool isChallengeWave, float duration)
        {
            if (waveNumberText != null)
            {
                string waveLabel = waveConfig != null && waveConfig.wavesToWin > 0
                    ? $"WAVE {waveNumber} / {waveConfig.wavesToWin}"
                    : $"WAVE {waveNumber}";
                waveNumberText.text = isChallengeWave ? $"{waveLabel} [CHALLENGE]" : waveLabel;
                waveNumberText.color = isChallengeWave ? challengeCounterColor : Color.white;
            }

            string format = isChallengeWave
                ? (waveConfig != null ? waveConfig.challengeBannerFormat : "WAVE {0} - CLEAR ALL ENEMIES!")
                : (waveConfig != null ? waveConfig.standardBannerFormat : "WAVE {0}");

            string message = string.IsNullOrEmpty(format) ? $"WAVE {waveNumber}" : string.Format(format, waveNumber);
            ShowWaveBanner(message, isChallengeWave);
        }

        private void HandleWaveTimerUpdated(float timeRemaining, float totalDuration, bool isEndRush)
        {
            if (waveStatusText == null) return;

            int secs = Mathf.CeilToInt(Mathf.Max(0f, timeRemaining));
            waveStatusText.text = isEndRush ? $"RUSH! {secs / 60:00}:{secs % 60:00}" : $"{secs / 60:00}:{secs % 60:00}";
            waveStatusText.color = isEndRush ? endRushTimerColor : normalTimerColor;
        }

        private void HandleChallengeEnemiesUpdated(int remainingEnemies, int totalEnemies)
        {
            if (waveStatusText == null) return;
            waveStatusText.text = $"ENEMIES LEFT: {remainingEnemies}";
            waveStatusText.color = challengeCounterColor;
        }

        private void ShowWaveBanner(string message, bool isChallenge)
        {
            if (bannerText != null) bannerText.text = message;
            if (bannerBackgroundImage != null) bannerBackgroundImage.color = isChallenge ? challengeBannerColor : standardBannerColor;
            if (bannerCanvasGroup != null)
            {
                bannerCanvasGroup.alpha = 1f;
                bannerTimer = isChallenge ? bannerHoldDuration * 1.45f : bannerHoldDuration;
            }
        }

        private void HandleSpecialAbilityChanged(SpecialAbilityType ability, Sprite icon)
        {
            bool unlocked = ability != SpecialAbilityType.None;
            if (abilitySlotRoot != null) abilitySlotRoot.SetActive(unlocked);
            if (!unlocked) return;

            if (abilityIconImage != null)
            {
                abilityIconImage.sprite = icon;
                abilityIconImage.preserveAspect = true;
                abilityIconImage.enabled = icon != null;
            }

            if (abilityNameText != null)
            {
                string label = abilityConfig != null ? abilityConfig.GetTitle(ability) : ability.ToString();
                abilityNameText.text = label;
                abilityNameText.color = abilityReadyColor;
            }

            HandleSpecialAbilityCooldownUpdated(0f, abilityConfig != null ? abilityConfig.GetCooldown(ability) : 0f);
        }

        private void HandleSpecialAbilityCooldownUpdated(float remaining, float duration)
        {
            bool onCooldown = remaining > 0.01f && duration > 0.01f;
            if (abilityCooldownOverlay != null)
            {
                abilityCooldownOverlay.fillAmount = onCooldown ? Mathf.Clamp01(remaining / duration) : 0f;
            }

            if (abilityCooldownText != null)
            {
                abilityCooldownText.gameObject.SetActive(onCooldown);
                if (onCooldown) abilityCooldownText.text = $"{remaining:0.0}S";
            }

            if (abilityNameText != null)
            {
                abilityNameText.color = onCooldown ? abilityCooldownColor : abilityReadyColor;
            }
        }
    }
}
