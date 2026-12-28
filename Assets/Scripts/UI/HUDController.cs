using UnityEngine;
using UnityEngine.UI;
using ArenaSurvivor.Core;
using ArenaSurvivor.Waves;

namespace ArenaSurvivor.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("Root Panel")]
        [SerializeField] private GameObject panelRoot;

        [Header("Health Bar")]
        [SerializeField] private Image hpFillImage;
        [SerializeField] private Text hpValueText;
        [SerializeField] private Color hpBarColor = new Color(0.92f, 0.19f, 0.22f, 1f);

        [Header("XP Progress")]
        [SerializeField] private Image xpFillImage;
        [SerializeField] private Text xpValueText;
        [SerializeField] private Text levelText;
        [SerializeField] private Color xpBarColor = new Color(0.22f, 0.86f, 0.36f, 1f);

        [Header("Wave & Weapons")]
        [SerializeField] private Text waveNumberText;
        [SerializeField] private Text waveStatusText;
        [SerializeField] private Text weaponCountText;

        [Header("Wave Banner")]
        [SerializeField] private CanvasGroup bannerCanvasGroup;
        [SerializeField] private Image bannerBackgroundImage;
        [SerializeField] private Text bannerText;
        [SerializeField] private WaveSystemConfig waveConfig;

        [Header("Damage Flash")]
        [SerializeField] private Image damageFlashOverlay;

        [Header("Colors & Timings")]
        [SerializeField] private Color normalTimerColor = Color.white;
        [SerializeField] private Color endRushTimerColor = new Color(1f, 0.34f, 0.34f, 1f);
        [SerializeField] private Color challengeCounterColor = new Color(1f, 0.82f, 0.25f, 1f);
        [SerializeField] private Color standardBannerColor = new Color(0.14f, 0.24f, 0.42f, 0.9f);
        [SerializeField] private Color challengeBannerColor = new Color(0.68f, 0.14f, 0.18f, 0.94f);
        [Range(0.5f, 6f)] [SerializeField] private float bannerHoldDuration = 2.4f;

        private float bannerTimer;
        private float damageFlashAlpha;

        private void Awake()
        {
            if (hpFillImage != null) hpFillImage.color = hpBarColor;
            if (xpFillImage != null) xpFillImage.color = xpBarColor;
            if (bannerCanvasGroup != null) bannerCanvasGroup.alpha = 0f;
            SetFlashAlpha(0f);
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnHealthChanged += HandleHealthChanged;
            GameEvents.OnPlayerDamaged += HandlePlayerDamaged;
            GameEvents.OnXPChanged += HandleXPChanged;
            GameEvents.OnWeaponCountChanged += HandleWeaponCountChanged;
            GameEvents.OnWaveStarted += HandleWaveStarted;
            GameEvents.OnWaveTimerUpdated += HandleWaveTimerUpdated;
            GameEvents.OnChallengeEnemiesUpdated += HandleChallengeEnemiesUpdated;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnHealthChanged -= HandleHealthChanged;
            GameEvents.OnPlayerDamaged -= HandlePlayerDamaged;
            GameEvents.OnXPChanged -= HandleXPChanged;
            GameEvents.OnWeaponCountChanged -= HandleWeaponCountChanged;
            GameEvents.OnWaveStarted -= HandleWaveStarted;
            GameEvents.OnWaveTimerUpdated -= HandleWaveTimerUpdated;
            GameEvents.OnChallengeEnemiesUpdated -= HandleChallengeEnemiesUpdated;
        }

        private void Update()
        {
            if (bannerCanvasGroup != null && bannerTimer > 0f)
            {
                bannerTimer -= Time.unscaledDeltaTime;
                bannerCanvasGroup.alpha = bannerTimer > 0.45f ? 1f : Mathf.Clamp01(bannerTimer / 0.45f);
            }

            if (damageFlashAlpha > 0f)
            {
                damageFlashAlpha = Mathf.MoveTowards(damageFlashAlpha, 0f, Time.unscaledDeltaTime * 2.2f);
                SetFlashAlpha(damageFlashAlpha);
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
                damageFlashAlpha = 0f;
                SetFlashAlpha(0f);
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

        private void HandlePlayerDamaged(float damage) => damageFlashAlpha = 0.28f;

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
            if (waveNumber <= 1)
            {
                damageFlashAlpha = 0f;
                SetFlashAlpha(0f);
            }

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

        private void SetFlashAlpha(float alpha)
        {
            if (damageFlashOverlay == null) return;
            Color c = damageFlashOverlay.color;
            c.a = alpha;
            damageFlashOverlay.color = c;
        }
    }
}
