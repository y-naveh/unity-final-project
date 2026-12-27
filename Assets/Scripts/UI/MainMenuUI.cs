using UnityEngine;
using UnityEngine.UI;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;

namespace ArenaSurvivor.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Panel & Cover Art")]
        [SerializeField] private GameObject panelRoot;
        [Tooltip("Assign any Sprite to this Image to change the Start Screen background.")]
        [SerializeField] private Image backgroundCoverImage;

        [Header("Best Records")]
        [SerializeField] private Text bestWaveText;

        [Header("Buttons")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button quitButton;

        public Image BackgroundCoverImage => backgroundCoverImage;

        private void Awake()
        {
            if (startButton != null) startButton.onClick.AddListener(OnStartClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnBestWaveChanged += HandleBestWaveChanged;
            RefreshBestWave();
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnBestWaveChanged -= HandleBestWaveChanged;
        }

        private void HandleGameStateChanged(GameState state)
        {
            bool isMainMenu = state == GameState.MainMenu;
            if (panelRoot != null) panelRoot.SetActive(isMainMenu);
            if (isMainMenu) RefreshBestWave();
        }

        private void HandleBestWaveChanged(int bestWave)
        {
            UpdateBestWaveLabel(bestWave);
        }

        private void RefreshBestWave()
        {
            int bestWave = GameManager.Instance != null ? GameManager.Instance.BestWave : SaveData.LoadBestWave();
            int bestKills = GameManager.Instance != null ? GameManager.Instance.BestKills : SaveData.LoadBestKills();
            UpdateBestWaveLabel(bestWave, bestKills);
        }

        private void UpdateBestWaveLabel(int bestWave, int bestKills = -1)
        {
            if (bestWaveText == null) return;
            int resolvedKills = bestKills >= 0 ? bestKills : SaveData.LoadBestKills();
            bestWaveText.text = $"BEST WAVE: {Mathf.Max(0, bestWave)}   |   BEST KILLS: {Mathf.Max(0, resolvedKills)}";
        }

        private void OnStartClicked()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            if (GameManager.Instance != null) GameManager.Instance.HandleStartClicked();
        }

        private void OnQuitClicked()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            if (GameManager.Instance != null) GameManager.Instance.QuitGame();
        }
    }
}
