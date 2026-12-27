using System.Collections;
using UnityEngine;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Enemies;
using ArenaSurvivor.Pickups;
using ArenaSurvivor.Player;
using ArenaSurvivor.UI;
using ArenaSurvivor.Upgrades;
using ArenaSurvivor.Waves;
using ArenaSurvivor.Weapons;

namespace ArenaSurvivor.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Configuration")]
        [SerializeField] private GameBalanceConfig balanceConfig;

        [Header("Scene Systems")]
        [SerializeField] private ArenaBounds arenaBounds;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerXP playerXP;
        [SerializeField] private WeaponOrbitController weaponOrbitController;
        [SerializeField] private WaveManager waveManager;
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private ControlsRulesUI controlsRulesUI;

        [Header("Startup")]
        [SerializeField] private bool startInMainMenu = true;

        [Header("Game Over Flow")]
        [Tooltip("Unscaled delay in seconds after player HP reaches 0 before showing the Game Over screen.")]
        [Range(0.2f, 3f)] [SerializeField] private float gameOverDelaySeconds = 1f;

        private Coroutine deathSequenceCoroutine;

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public bool IsPlaying => CurrentState == GameState.Playing;
        public bool HasPendingUpgrades => upgradeManager != null && upgradeManager.HasPendingOrActiveUpgrades;
        public bool HasCompletedSessionIntro => hasCompletedSessionIntro;
        public GameBalanceConfig BalanceConfig => balanceConfig;
        public int EnemiesDefeated { get; private set; }
        public float TimeSurvived { get; private set; }
        public int BestWave { get; private set; }
        public int BestKills { get; private set; }
        public bool IsNewBestWaveThisRun { get; private set; }

        private static bool hasCompletedSessionIntro;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSessionState()
        {
            hasCompletedSessionIntro = false;
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
            BestWave = SaveData.LoadBestWave();
            BestKills = SaveData.LoadBestKills();
        }

        private void OnValidate()
        {
            gameOverDelaySeconds = Mathf.Clamp(gameOverDelaySeconds, 0.2f, 3f);
        }

        private void OnEnable()
        {
            GameEvents.OnLevelUp += HandleLevelUp;
            GameEvents.OnWaveStarted += HandleWaveStarted;
            GameEvents.OnWaveEnded += HandleWaveEnded;
        }

        private void OnDisable()
        {
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnWaveStarted -= HandleWaveStarted;
            GameEvents.OnWaveEnded -= HandleWaveEnded;
        }

        private void OnDestroy()
        {
            CancelDeathSequence();
            Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }

        private void OnApplicationQuit()
        {
            Time.timeScale = 1f;
            SaveData.Flush();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveData.Flush();
        }

        private void Start()
        {
            if (arenaBounds != null) arenaBounds.RebuildArenaGeometry();

            if (startInMainMenu) EnterMainMenu();
            else StartNewRun();
        }

        private void Update()
        {
            if (CurrentState == GameState.Playing)
            {
                TimeSurvived += Time.deltaTime;
            }

            if (InputHelper.WasPausePressed())
            {
                if (CurrentState == GameState.Playing || CurrentState == GameState.Paused)
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
                    TogglePause();
                }
                else if (CurrentState == GameState.HowToPlay)
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
                    ReturnToMainMenu();
                }
            }
        }

        public void HandleStartClicked()
        {
            if (!hasCompletedSessionIntro) OpenHowToPlay();
            else StartNewRun();
        }

        public void CompleteIntroAndStartMission()
        {
            hasCompletedSessionIntro = true;
            StartNewRun();
        }

        public void OpenHowToPlay()
        {
            Time.timeScale = 1f;
            EnsureControlsRulesActive();
            SetState(GameState.HowToPlay);
        }

        private void EnsureControlsRulesActive()
        {
            if (controlsRulesUI == null)
            {
                controlsRulesUI = FindFirstObjectByType<ControlsRulesUI>(FindObjectsInactive.Include);
            }

            if (controlsRulesUI != null && !controlsRulesUI.gameObject.activeSelf)
            {
                controlsRulesUI.gameObject.SetActive(true);
            }
        }

        public void StartNewRun()
        {
            CancelDeathSequence();
            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.StopIntroVoice();
            ClearAllDynamicEntities();

            EnemiesDefeated = 0;
            TimeSurvived = 0f;
            IsNewBestWaveThisRun = false;

            if (upgradeManager != null) upgradeManager.ClearUpgradeQueue();
            if (arenaBounds != null) arenaBounds.RebuildArenaGeometry();
            if (playerController != null) playerController.ResetPlayer();
            if (playerHealth != null) playerHealth.ResetHealth();
            if (playerXP != null) playerXP.ResetXP();
            if (weaponOrbitController != null) weaponOrbitController.ResetWeapons();

            SetState(GameState.Playing);

            if (waveManager != null) waveManager.StartWaves();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayBGM();
        }

        public void RestartRun() => StartNewRun();

        public void ReturnToMainMenu() => EnterMainMenu();

        private void EnterMainMenu()
        {
            CancelDeathSequence();
            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.StopIntroVoice();

            if (waveManager != null) waveManager.StopAndReset();
            if (upgradeManager != null) upgradeManager.ClearUpgradeQueue();
            ClearAllDynamicEntities();

            if (playerController != null) playerController.ResetPlayer();
            if (playerHealth != null) playerHealth.ResetHealth();
            if (playerXP != null) playerXP.ResetXP();
            if (weaponOrbitController != null) weaponOrbitController.ResetWeapons();

            if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();

            SetState(GameState.MainMenu);
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing) PauseGame();
            else if (CurrentState == GameState.Paused) ResumeGame();
        }

        public void PauseGame()
        {
            if (CurrentState != GameState.Playing) return;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void RegisterEnemyDefeated()
        {
            EnemiesDefeated++;
            GameEvents.RaiseEnemyDefeated(EnemiesDefeated);
        }

        public void BeginPlayerDeathSequence()
        {
            if (CurrentState != GameState.Playing) return;

            CancelDeathSequence();
            if (upgradeManager != null) upgradeManager.ClearUpgradeQueue();
            if (waveManager != null) waveManager.StopWavesPreserveStats();

            // Keep timeScale = 1 during breakdown beat while pausing gameplay via PlayerDying state
            SetState(GameState.PlayerDying);
            deathSequenceCoroutine = StartCoroutine(DelayedGameOverRoutine());
        }

        private IEnumerator DelayedGameOverRoutine()
        {
            float remaining = Mathf.Max(0f, gameOverDelaySeconds);
            while (remaining > 0f)
            {
                remaining -= Time.unscaledDeltaTime;
                yield return null;
            }

            deathSequenceCoroutine = null;
            if (CurrentState == GameState.PlayerDying)
            {
                FinishRun(isVictory: false);
            }
        }

        private void CancelDeathSequence()
        {
            if (deathSequenceCoroutine != null)
            {
                StopCoroutine(deathSequenceCoroutine);
                deathSequenceCoroutine = null;
            }
        }

        public void TriggerGameOver()
        {
            FinishRun(isVictory: false);
        }

        public void TriggerVictory()
        {
            FinishRun(isVictory: true);
        }

        private void FinishRun(bool isVictory)
        {
            if (CurrentState == GameState.GameOver || CurrentState == GameState.Victory) return;

            CancelDeathSequence();
            Time.timeScale = 0f;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopIntroVoice();
                if (isVictory) AudioManager.Instance.PlayVictory();
                AudioManager.Instance.PlayEndMusic();
            }

            if (upgradeManager != null) upgradeManager.ClearUpgradeQueue();
            if (waveManager != null) waveManager.StopWavesPreserveStats();

            int waveReached = waveManager != null ? Mathf.Max(1, waveManager.CurrentWave) : 1;
            TryUpdateBestWave(waveReached);
            if (SaveData.TrySaveBestKills(EnemiesDefeated, out int updatedBestKills))
            {
                BestKills = updatedBestKills;
            }
            else
            {
                BestKills = Mathf.Max(BestKills, updatedBestKills);
            }

            SetState(isVictory ? GameState.Victory : GameState.GameOver);

            RunStats stats = new RunStats
            {
                WaveReached = waveReached,
                BestWave = BestWave,
                IsNewBestWave = IsNewBestWaveThisRun,
                IsVictory = isVictory,
                LevelReached = playerXP != null ? playerXP.CurrentLevel : 1,
                EnemiesDefeated = EnemiesDefeated,
                BestKills = BestKills,
                TimeSurvived = TimeSurvived
            };
            GameEvents.RaiseGameOver(stats);
        }

        private void HandleWaveStarted(int waveNumber, bool isChallengeWave, float duration)
        {
            TryUpdateBestWave(waveNumber);
        }

        private void HandleWaveEnded(int completedWave)
        {
            TryUpdateBestWave(completedWave);
        }

        private void TryUpdateBestWave(int wave)
        {
            if (!SaveData.TrySaveBestWave(wave, out int updatedBest)) return;

            BestWave = updatedBest;
            IsNewBestWaveThisRun = true;
            GameEvents.RaiseBestWaveChanged(BestWave);
        }

        private void HandleLevelUp(int newLevel)
        {
            if (CurrentState != GameState.Playing && CurrentState != GameState.LevelUp) return;
            if (upgradeManager == null) return;

            upgradeManager.EnqueueLevelUpUpgrade(newLevel);
            ProcessUpgradeQueue();
        }

        public void GrantWaveUpgrades(int completedWave, int upgradeCount, string headerTitle)
        {
            if (upgradeCount <= 0) return;
            if (CurrentState != GameState.Playing && CurrentState != GameState.LevelUp) return;
            if (upgradeManager == null) return;

            upgradeManager.EnqueueWaveUpgrades(completedWave, upgradeCount, headerTitle);
            ProcessUpgradeQueue();
        }

        private void ProcessUpgradeQueue()
        {
            if (upgradeManager == null || CurrentState == GameState.LevelUp) return;

            Time.timeScale = 0f;
            SetState(GameState.LevelUp);

            if (AudioManager.Instance != null) AudioManager.Instance.PlayLevelUp();

            if (!upgradeManager.TryPresentNextQueuedUpgrade())
            {
                Time.timeScale = 1f;
                SetState(GameState.Playing);
            }
        }

        public void CompleteUpgradeSelection()
        {
            if (CurrentState != GameState.LevelUp) return;

            if (upgradeManager != null && upgradeManager.TryPresentNextQueuedUpgrade())
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayLevelUp();
                return;
            }

            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.StopIntroVoice();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetState(GameState newState)
        {
            CurrentState = newState;
            GameEvents.RaiseGameStateChanged(newState);
        }

        private void ClearAllDynamicEntities()
        {
            if (waveManager != null) waveManager.CancelPendingSpawns();
            EnemyBase.DespawnAllEnemies(playVfx: false);
            AlienSplatPool.ClearAllActiveSplats();
            Projectile.ClearAllProjectiles();
            ExplodingEgg.ClearAllEggs();
            XPOrb.ClearAllOrbs();
            HealthCrystal.ClearAllCrystals();
        }
    }
}
