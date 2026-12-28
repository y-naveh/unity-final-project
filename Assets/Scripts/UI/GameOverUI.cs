using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;

namespace ArenaSurvivor.UI
{
    public class GameOverUI : MonoBehaviour
    {
        [Header("Panel & Header")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;

        [Space]
        [Header("Victory & Defeat Copy / Colors")]
        [SerializeField] private string victoryTitle = "VICTORY!";
        [SerializeField] private string defeatTitle = "DEFEAT";
        [SerializeField] private string victorySubtitle = "Spaceship Secured - Crew Saved!";
        [SerializeField] private string defeatSubtitle = "Robot Destroyed - Crew Lost";
        [SerializeField] private Color victoryTitleColor = new Color(1f, 0.86f, 0.32f, 1f);
        [SerializeField] private Color defeatTitleColor = new Color(1f, 0.32f, 0.32f, 1f);
        [SerializeField] private Color victorySubtitleColor = new Color(0.45f, 0.94f, 1f, 1f);
        [SerializeField] private Color defeatSubtitleColor = new Color(1f, 0.68f, 0.68f, 1f);

        [Space]
        [Header("Run Stats (Victory = Kills Only, Defeat = Wave Only)")]
        [SerializeField] private Text waveReachedText;
        [SerializeField] private Text bestWaveText;
        [SerializeField] private GameObject newBestBadge;
        [SerializeField] private Text levelReachedText;
        [SerializeField] private Text enemiesDefeatedText;
        [SerializeField] private string victoryKillsFormat = "ALIENS ELIMINATED: {0}";
        [SerializeField] private string defeatWaveFormat = "REACHED WAVE {0}";

        [Space]
        [Header("Buttons")]
        [SerializeField] private Button restartButton;
        [SerializeField] private Text restartButtonLabel;
        [SerializeField] private Button mainMenuButton;

        [Space]
        [Header("Fade In")]
        [Range(0f, 1f)] [SerializeField] private float fadeInDuration = 0.28f;

        private CanvasGroup panelCanvasGroup;
        private Coroutine fadeCoroutine;

        private void Awake()
        {
            if (restartButton != null) restartButton.onClick.AddListener(OnRestartClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            if (panelRoot != null)
            {
                panelCanvasGroup = panelRoot.GetComponent<CanvasGroup>();
                if (panelCanvasGroup == null) panelCanvasGroup = panelRoot.AddComponent<CanvasGroup>();
                panelRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (restartButton != null) restartButton.onClick.RemoveListener(OnRestartClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);
        }

        private void OnValidate()
        {
            fadeInDuration = Mathf.Clamp01(fadeInDuration);
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnGameOver += HandleGameOver;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnGameOver -= HandleGameOver;
            StopFadeCoroutine();
        }

        private void HandleGameStateChanged(GameState state)
        {
            bool showScreen = state == GameState.GameOver || state == GameState.Victory;
            StopFadeCoroutine();

            if (panelRoot != null) panelRoot.SetActive(showScreen);
            if (showScreen && panelCanvasGroup != null)
            {
                if (fadeInDuration > 0.01f && gameObject.activeInHierarchy)
                {
                    fadeCoroutine = StartCoroutine(FadeInRoutine());
                }
                else
                {
                    panelCanvasGroup.alpha = 1f;
                }
            }
        }

        private IEnumerator FadeInRoutine()
        {
            panelCanvasGroup.alpha = 0f;
            float elapsed = 0f;
            while (elapsed < fadeInDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                panelCanvasGroup.alpha = Mathf.Clamp01(elapsed / fadeInDuration);
                yield return null;
            }
            panelCanvasGroup.alpha = 1f;
            fadeCoroutine = null;
        }

        private void StopFadeCoroutine()
        {
            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
                fadeCoroutine = null;
            }
        }

        private void HandleGameOver(RunStats stats)
        {
            bool isVictory = stats.IsVictory;
            ApplyHeaderStyle(isVictory);
            ApplySingleStatDisplay(stats, isVictory);
        }

        private void ApplyHeaderStyle(bool isVictory)
        {
            if (titleText != null)
            {
                titleText.text = isVictory ? victoryTitle : defeatTitle;
                titleText.color = isVictory ? victoryTitleColor : defeatTitleColor;
            }

            if (subtitleText != null)
            {
                subtitleText.gameObject.SetActive(true);
                subtitleText.text = isVictory ? victorySubtitle : defeatSubtitle;
                subtitleText.color = isVictory ? victorySubtitleColor : defeatSubtitleColor;
            }

            if (restartButtonLabel != null)
            {
                restartButtonLabel.text = isVictory ? "PLAY AGAIN" : "RESTART";
            }
        }

        private void ApplySingleStatDisplay(RunStats stats, bool isVictory)
        {
            // Keep End screens ultra-clean: Victory shows Kills only, Defeat shows Wave Reached only
            if (bestWaveText != null) bestWaveText.gameObject.SetActive(false);
            if (newBestBadge != null) newBestBadge.SetActive(false);
            if (levelReachedText != null) levelReachedText.gameObject.SetActive(false);

            if (enemiesDefeatedText != null)
            {
                enemiesDefeatedText.gameObject.SetActive(isVictory);
                if (isVictory)
                {
                    string fmt = string.IsNullOrEmpty(victoryKillsFormat) ? "ALIENS ELIMINATED: {0}" : victoryKillsFormat;
                    enemiesDefeatedText.text = string.Format(fmt, stats.EnemiesDefeated);
                }
            }

            if (waveReachedText != null)
            {
                waveReachedText.gameObject.SetActive(!isVictory);
                if (!isVictory)
                {
                    string fmt = string.IsNullOrEmpty(defeatWaveFormat) ? "REACHED WAVE {0}" : defeatWaveFormat;
                    waveReachedText.text = string.Format(fmt, stats.WaveReached);
                }
            }
        }

        private void OnRestartClicked()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            if (GameManager.Instance != null) GameManager.Instance.RestartRun();
        }

        private void OnMainMenuClicked()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            if (GameManager.Instance != null) GameManager.Instance.ReturnToMainMenu();
        }
    }
}
