using UnityEngine;
using UnityEngine.UI;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;

namespace ArenaSurvivor.UI
{
    /// <summary>
    /// Controls the Start Screen overlay showing the game title, Start button, and Quit button.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Panel & Cover Art")]
        [SerializeField] private GameObject panelRoot;
        [Tooltip("Assign any Sprite to this Image to change the Start Screen background.")]
        [SerializeField] private Image backgroundCoverImage;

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
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (panelRoot != null) panelRoot.SetActive(state == GameState.MainMenu);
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
