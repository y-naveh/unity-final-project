using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;
using ArenaSurvivor.Waves;

namespace ArenaSurvivor.UI
{
    public class ControlsRulesUI : MonoBehaviour
    {
        [Header("Persistent CRT Bezel")]
        [SerializeField] private GameObject crtFrameOverlay;
        [SerializeField] private bool keepCrtOverlayDuringGameplay = true;

        [Header("Root & Intro Stages")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private GameObject introViewportRoot;
        [SerializeField] private GameObject pcScreenRoot;
        [SerializeField] private RectTransform warningPopupRect;
        [SerializeField] private Image warningPopupImage;
        [SerializeField] private RectTransform voicePopupRect;
        [SerializeField] private IntroWaveformVisualizer waveformVisualizer;
        [SerializeField] private Text voiceSubtitleText;
        [SerializeField] private GameObject skipPromptRoot;

        [Header("Stage 4: Control Manual")]
        [SerializeField] private GameObject manualBackdropRoot;
        [SerializeField] private GameObject manualCardRoot;
        [SerializeField] private Text objectiveBannerText;
        [SerializeField] private WaveSystemConfig waveConfig;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button backButton;

        [Header("Intro Timings")]
        [Range(0.2f, 5f)] [SerializeField] private float computerScreenDuration = 1.2f;
        [Range(0.2f, 5f)] [SerializeField] private float warningAlertDuration = 1.4f;
        [Range(0.08f, 0.8f)] [SerializeField] private float warningPopDuration = 0.25f;
        [Range(0.08f, 0.8f)] [SerializeField] private float voicePopDuration = 0.22f;
        [Range(0f, 2f)] [SerializeField] private float voiceEndBuffer = 0.35f;
        [Range(1f, 20f)] [SerializeField] private float fallbackVoiceDuration = 10f;

        [Header("Warning Flash Colors")]
        [SerializeField] private Color warningBrightColor = Color.white;
        [SerializeField] private Color warningAmberColor = new Color(1f, 0.62f, 0.28f, 1f);
        [SerializeField] private Color warningCrimsonColor = new Color(0.62f, 0.14f, 0.16f, 1f);
        [SerializeField] private Color warningDimmedTint = new Color(0.56f, 0.24f, 0.26f, 1f);

        [Header("Voice Subtitle")]
        [TextArea(2, 4)]
        [SerializeField] private string voiceSubtitleCopy =
            "They're inside—the crew is gone! I've deployed the combat robot, you're our last hope. Uploading the controls now... please, save us!";

        private Coroutine introCoroutine;
        private Coroutine warningFlashCoroutine;
        private bool isIntroSequenceActive;
        private bool isWarningDimmed;
        private bool hasReleasedInitialInput;
        private float skipUnlockTime;

        private void Awake()
        {
            if (continueButton != null) continueButton.onClick.AddListener(OnContinueClicked);
            if (backButton != null) backButton.onClick.AddListener(OnBackClicked);
            if (panelRoot != null) panelRoot.SetActive(false);
            if (crtFrameOverlay != null) crtFrameOverlay.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            StopAllIntroActivity();
        }

        private void Update()
        {
            if (!isIntroSequenceActive) return;

            if (!hasReleasedInitialInput)
            {
                if (!InputHelper.IsIntroSkipHeld()) hasReleasedInitialInput = true;
                return;
            }

            if (Time.unscaledTime < skipUnlockTime) return;

            if (InputHelper.WasIntroSkipPressed())
            {
                EnterControlManualStage();
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            UpdateCrtOverlayVisibility(state);

            bool isHowToPlay = state == GameState.HowToPlay;
            if (panelRoot != null) panelRoot.SetActive(isHowToPlay);

            if (isHowToPlay) BeginIntroSequence();
            else StopAllIntroActivity();
        }

        private void UpdateCrtOverlayVisibility(GameState state)
        {
            if (crtFrameOverlay == null) return;

            bool showCrt = state == GameState.HowToPlay || (keepCrtOverlayDuringGameplay && state != GameState.MainMenu);
            crtFrameOverlay.SetActive(showCrt);
        }

        private void BeginIntroSequence()
        {
            StopAllIntroActivity();
            RefreshObjectiveBanner();

            isIntroSequenceActive = true;
            isWarningDimmed = false;
            hasReleasedInitialInput = false;
            // Require button release plus a short delay so clicking START can never skip Stage 1 on frame 0
            skipUnlockTime = Time.unscaledTime + 0.35f;

            if (manualBackdropRoot != null) manualBackdropRoot.SetActive(false);
            if (manualCardRoot != null) manualCardRoot.SetActive(false);
            if (introViewportRoot != null) introViewportRoot.SetActive(true);
            if (skipPromptRoot != null) skipPromptRoot.SetActive(true);
            if (pcScreenRoot != null) pcScreenRoot.SetActive(true);
            if (warningPopupRect != null) warningPopupRect.gameObject.SetActive(false);
            if (voicePopupRect != null) voicePopupRect.gameObject.SetActive(false);

            introCoroutine = StartCoroutine(IntroSequenceRoutine());
        }

        private IEnumerator IntroSequenceRoutine()
        {
            yield return WaitUnscaled(computerScreenDuration);

            // Stage 2: Smooth full-screen warning pop-up + alarm + continuous flash
            yield return StartCoroutine(ShowWarningStageRoutine());

            // Stage 3: Offset rectangular Voice pop-up ON TOP of gently dimmed flashing Warning
            yield return StartCoroutine(ShowVoiceStageRoutine());

            // Stage 4: Reveal live spaceship arena behind the clean Control Manual
            EnterControlManualStage();
        }

        private IEnumerator ShowWarningStageRoutine()
        {
            isWarningDimmed = false;
            if (warningPopupRect != null)
            {
                warningPopupRect.gameObject.SetActive(true);
                warningPopupRect.localScale = Vector3.one * 0.15f;
            }
            if (warningPopupImage != null) warningPopupImage.color = warningBrightColor;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetIntroAlertDuck(true);
                AudioManager.Instance.PlayWarningAlert();
            }

            StartWarningFlash();
            yield return StartCoroutine(PopScaleRoutine(warningPopupRect, 0.15f, 1f, warningPopDuration));
            yield return WaitUnscaled(warningAlertDuration);
        }

        private IEnumerator ShowVoiceStageRoutine()
        {
            isWarningDimmed = true;

            if (voiceSubtitleText != null) voiceSubtitleText.text = voiceSubtitleCopy;
            if (voicePopupRect != null)
            {
                voicePopupRect.gameObject.SetActive(true);
                voicePopupRect.localScale = Vector3.one * 0.2f;
            }

            yield return StartCoroutine(PopScaleRoutine(voicePopupRect, 0.2f, 1f, voicePopDuration));

            float clipLength = AudioManager.Instance != null ? AudioManager.Instance.PlayIntroVoice() : 0f;
            if (waveformVisualizer != null) waveformVisualizer.SetVisualizing(true);

            float waitSeconds = clipLength > 0.05f ? clipLength + voiceEndBuffer : fallbackVoiceDuration;
            yield return WaitUnscaled(waitSeconds);
        }

        private void EnterControlManualStage()
        {
            StopAllIntroActivity();
            RefreshObjectiveBanner();

            if (introViewportRoot != null) introViewportRoot.SetActive(false);
            if (skipPromptRoot != null) skipPromptRoot.SetActive(false);
            if (manualBackdropRoot != null) manualBackdropRoot.SetActive(true);
            if (manualCardRoot != null) manualCardRoot.SetActive(true);
        }

        private void RefreshObjectiveBanner()
        {
            if (objectiveBannerText == null) return;

            int wavesToWin = waveConfig != null ? waveConfig.wavesToWin : 10;
            objectiveBannerText.text = wavesToWin > 0
                ? $"{wavesToWin} ENEMY WAVES DETECTED INCOMING — DEFEAT ALL {wavesToWin} WAVES TO WIN"
                : "ENDLESS ENEMY WAVES DETECTED — SURVIVE AS LONG AS POSSIBLE";
        }

        private void StartWarningFlash()
        {
            if (warningFlashCoroutine != null) StopCoroutine(warningFlashCoroutine);
            warningFlashCoroutine = StartCoroutine(WarningFlashRoutine());
        }

        private IEnumerator WarningFlashRoutine()
        {
            float elapsed = 0f;
            while (true)
            {
                elapsed += Time.unscaledDeltaTime;
                if (warningPopupImage != null)
                {
                    if (isWarningDimmed)
                    {
                        float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * 4.5f);
                        warningPopupImage.color = Color.Lerp(warningCrimsonColor, warningDimmedTint, pulse);
                    }
                    else
                    {
                        float wave = Mathf.PingPong(elapsed * 3.8f, 1f);
                        warningPopupImage.color = wave < 0.5f
                            ? Color.Lerp(warningBrightColor, warningAmberColor, wave * 2f)
                            : Color.Lerp(warningAmberColor, warningCrimsonColor, (wave - 0.5f) * 2f);
                    }
                }
                yield return null;
            }
        }

        private static IEnumerator PopScaleRoutine(RectTransform target, float fromScale, float toScale, float duration)
        {
            if (target == null) yield break;

            float dur = Mathf.Max(0.05f, duration);
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float eased = 1f - Mathf.Pow(1f - u, 3f);
                target.localScale = Vector3.one * Mathf.Lerp(fromScale, toScale, eased);
                yield return null;
            }
            target.localScale = Vector3.one * toScale;
        }

        private static IEnumerator WaitUnscaled(float seconds)
        {
            float remaining = Mathf.Max(0f, seconds);
            while (remaining > 0f)
            {
                remaining -= Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private void StopAllIntroActivity()
        {
            isIntroSequenceActive = false;
            isWarningDimmed = false;

            if (introCoroutine != null)
            {
                StopCoroutine(introCoroutine);
                introCoroutine = null;
            }
            if (warningFlashCoroutine != null)
            {
                StopCoroutine(warningFlashCoroutine);
                warningFlashCoroutine = null;
            }
            if (waveformVisualizer != null) waveformVisualizer.SetVisualizing(false);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetIntroAlertDuck(false);
                AudioManager.Instance.StopIntroVoice();
            }
        }

        private void OnContinueClicked()
        {
            StopAllIntroActivity();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            if (GameManager.Instance != null) GameManager.Instance.CompleteIntroAndStartMission();
        }

        private void OnBackClicked()
        {
            StopAllIntroActivity();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            if (GameManager.Instance != null) GameManager.Instance.ReturnToMainMenu();
        }
    }
}
