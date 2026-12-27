using UnityEngine;
using UnityEngine.UI;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;

namespace ArenaSurvivor.UI
{
    /// <summary>
    /// Controls the Pause menu overlay, action buttons, and persisted Music/SFX volume sliders.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [Header("Panel & Buttons")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button quitButton;

        [Space]
        [Header("Audio Volume Sliders")]
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Text musicVolumeValueText;
        [SerializeField] private Text sfxVolumeValueText;

        private bool hasPendingVolumeFlush;

        private void Awake()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(OnResumeClicked);
            if (restartButton != null) restartButton.onClick.AddListener(OnRestartClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);

            if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
            if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            SyncVolumeSliders();
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            FlushPendingVolumeChanges();
        }

        private void HandleGameStateChanged(GameState state)
        {
            bool isPaused = state == GameState.Paused;
            if (panelRoot != null) panelRoot.SetActive(isPaused);
            if (isPaused) SyncVolumeSliders();
            else FlushPendingVolumeChanges();
        }

        private void FlushPendingVolumeChanges()
        {
            if (!hasPendingVolumeFlush) return;
            hasPendingVolumeFlush = false;
            SaveData.Flush();
        }

        private void SyncVolumeSliders()
        {
            float musicVol = AudioManager.Instance != null ? AudioManager.Instance.MusicVolume : SaveData.LoadMusicVolume();
            float sfxVol = AudioManager.Instance != null ? AudioManager.Instance.SFXVolume : SaveData.LoadSfxVolume();

            if (musicVolumeSlider != null) musicVolumeSlider.SetValueWithoutNotify(musicVol);
            if (sfxVolumeSlider != null) sfxVolumeSlider.SetValueWithoutNotify(sfxVol);
            UpdateVolumeLabel(musicVolumeValueText, musicVol);
            UpdateVolumeLabel(sfxVolumeValueText, sfxVol);
        }

        private void OnMusicVolumeChanged(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (AudioManager.Instance != null) AudioManager.Instance.ChangeMusicVolume(clamped);
            else SaveData.SaveMusicVolume(clamped);
            hasPendingVolumeFlush = true;
            UpdateVolumeLabel(musicVolumeValueText, clamped);
        }

        private void OnSfxVolumeChanged(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (AudioManager.Instance != null) AudioManager.Instance.ChangeSFXVolume(clamped);
            else SaveData.SaveSfxVolume(clamped);
            hasPendingVolumeFlush = true;
            UpdateVolumeLabel(sfxVolumeValueText, clamped);
        }

        private static void UpdateVolumeLabel(Text label, float normalizedVolume)
        {
            if (label != null) label.text = $"{Mathf.RoundToInt(Mathf.Clamp01(normalizedVolume) * 100f)}%";
        }

        private void OnResumeClicked()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            if (GameManager.Instance != null) GameManager.Instance.ResumeGame();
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

        private void OnQuitClicked()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            if (GameManager.Instance != null) GameManager.Instance.QuitGame();
        }
    }
}
