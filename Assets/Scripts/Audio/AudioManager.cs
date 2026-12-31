using System.Collections.Generic;
using UnityEngine;
using ArenaSurvivor.Core;

namespace ArenaSurvivor.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance() => Instance = null;

        [Header("Configuration")]
        [SerializeField] private AudioLibrary audioLibrary;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource uiSfxSource;
        [SerializeField] private AudioSource voiceSource;

        [Header("BGM Ducking & Crossfade")]
        [Tooltip("BGM volume multiplier while the Pause menu is open (music keeps playing silently underneath).")]
        [Range(0.05f, 1f)] [SerializeField] private float pauseBgmVolumeMultiplier = 0.28f;
        [Tooltip("BGM volume multiplier while the Upgrade Selection menu is open.")]
        [Range(0.05f, 1f)] [SerializeField] private float upgradeMenuBgmMultiplier = 0.55f;
        [Tooltip("BGM volume multiplier during the intro Warning alarm before Help.wav starts.")]
        [Range(0.05f, 1f)] [SerializeField] private float introWarningBgmMultiplier = 0.25f;
        [Tooltip("BGM volume multiplier during the short player death breakdown before End BGM starts.")]
        [Range(0f, 1f)] [SerializeField] private float playerDyingBgmMultiplier = 0.18f;
        [Tooltip("Duration in unscaled seconds for smooth BGM ducking/restore fades.")]
        [Range(0.05f, 1.5f)] [SerializeField] private float bgmFadeDuration = 0.2f;
        [Tooltip("Duration in unscaled seconds to fade out and fade in when switching music tracks.")]
        [Range(0.05f, 1.5f)] [SerializeField] private float bgmCrossfadeDuration = 0.35f;

        [Header("Special Ability SFX Tuning (Reuses Existing Clips)")]
        [Range(0.5f, 2f)] [SerializeField] private float abilityEggDropPitch = 0.72f;
        [Range(0.5f, 2f)] [SerializeField] private float abilityExplosionPitch = 1.12f;
        [Range(0.5f, 2f)] [SerializeField] private float abilityLaserPitch = 1.42f;
        [Range(0.5f, 2f)] [SerializeField] private float abilityShooterOrbPitch = 0.64f;
        [Range(0.2f, 1f)] [SerializeField] private float abilitySfxVolume = 0.78f;

        private readonly Dictionary<string, float> lastPlayTimes = new Dictionary<string, float>();
        private readonly float[] voiceSampleBuffer = new float[512];

        private GameState currentState = GameState.MainMenu;
        private bool isIntroAlertDucked;
        private float xpStreakTimer;
        private int xpStreakCount;
        private float currentBgmDuck = 1f;
        private float bgmTrackFade = 1f;
        private AudioClip pendingBgmClip;
        private bool hasPendingTrackSwitch;

        public bool IsVoicePlaying => voiceSource != null && voiceSource.isPlaying;
        public float IntroVoiceDuration => audioLibrary != null && audioLibrary.introVoiceClip != null ? audioLibrary.introVoiceClip.length : 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureAudioSources();
        }

        private void OnValidate()
        {
            pauseBgmVolumeMultiplier = Mathf.Clamp(pauseBgmVolumeMultiplier, 0.05f, 1f);
            upgradeMenuBgmMultiplier = Mathf.Clamp(upgradeMenuBgmMultiplier, 0.05f, 1f);
            introWarningBgmMultiplier = Mathf.Clamp(introWarningBgmMultiplier, 0.05f, 1f);
            playerDyingBgmMultiplier = Mathf.Clamp01(playerDyingBgmMultiplier);
            bgmFadeDuration = Mathf.Clamp(bgmFadeDuration, 0.05f, 1.5f);
            bgmCrossfadeDuration = Mathf.Clamp(bgmCrossfadeDuration, 0.05f, 1.5f);
            abilityEggDropPitch = Mathf.Clamp(abilityEggDropPitch, 0.5f, 2f);
            abilityExplosionPitch = Mathf.Clamp(abilityExplosionPitch, 0.5f, 2f);
            abilityLaserPitch = Mathf.Clamp(abilityLaserPitch, 0.5f, 2f);
            abilityShooterOrbPitch = Mathf.Clamp(abilityShooterOrbPitch, 0.5f, 2f);
            abilitySfxVolume = Mathf.Clamp(abilitySfxVolume, 0.2f, 1f);
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void HandleGameStateChanged(GameState newState)
        {
            currentState = newState;
            if (newState != GameState.HowToPlay) isIntroAlertDucked = false;
        }

        private void Update()
        {
            float unscaledDt = Time.unscaledDeltaTime;
            if (xpStreakTimer > 0f)
            {
                xpStreakTimer -= unscaledDt;
                if (xpStreakTimer <= 0f) xpStreakCount = 0;
            }

            UpdateBgmCrossfadeAndVolume(unscaledDt);
        }

        private void UpdateBgmCrossfadeAndVolume(float unscaledDt)
        {
            if (bgmSource == null || audioLibrary == null) return;

            float targetDuck = ComputeTargetBgmDuck();
            float duckRate = 1f / Mathf.Max(0.05f, bgmFadeDuration);
            currentBgmDuck = Mathf.MoveTowards(currentBgmDuck, targetDuck, unscaledDt * duckRate);

            float halfCrossfade = Mathf.Max(0.04f, bgmCrossfadeDuration * 0.5f);
            float switchRate = 1f / halfCrossfade;

            if (hasPendingTrackSwitch)
            {
                bgmTrackFade = Mathf.MoveTowards(bgmTrackFade, 0f, unscaledDt * switchRate);
                if (bgmTrackFade <= 0.001f) CommitPendingMusicTrack();
            }
            else if (bgmSource.isPlaying)
            {
                bgmTrackFade = Mathf.MoveTowards(bgmTrackFade, 1f, unscaledDt * switchRate);
            }

            ApplyCurrentBgmVolume();
        }

        private void ApplyCurrentBgmVolume()
        {
            if (bgmSource == null || audioLibrary == null) return;
            bgmSource.volume = audioLibrary.masterVolume * audioLibrary.bgmVolume * currentBgmDuck * bgmTrackFade;
        }

        private float ComputeTargetBgmDuck()
        {
            if (IsVoicePlaying) return Mathf.Clamp(audioLibrary.bgmDuckMultiplier, 0.05f, 1f);
            if (isIntroAlertDucked) return Mathf.Clamp(introWarningBgmMultiplier, 0.05f, 1f);
            if (currentState == GameState.Paused) return Mathf.Clamp(pauseBgmVolumeMultiplier, 0.05f, 1f);
            if (currentState == GameState.LevelUp) return Mathf.Clamp(upgradeMenuBgmMultiplier, 0.05f, 1f);
            if (currentState == GameState.PlayerDying) return Mathf.Clamp01(playerDyingBgmMultiplier);
            return 1f;
        }

        private void CommitPendingMusicTrack()
        {
            hasPendingTrackSwitch = false;
            if (pendingBgmClip == null)
            {
                if (bgmSource.isPlaying) bgmSource.Stop();
                bgmSource.clip = null;
                bgmTrackFade = 1f;
                return;
            }

            bgmSource.clip = pendingBgmClip;
            pendingBgmClip = null;
            bgmTrackFade = 0f;
            bgmSource.Play();
        }

        private void EnsureAudioSources()
        {
            bgmSource = EnsureSource(bgmSource, loop: true);
            sfxSource = EnsureSource(sfxSource, loop: false);
            uiSfxSource = EnsureSource(uiSfxSource, loop: false);
            uiSfxSource.ignoreListenerPause = true;
            voiceSource = EnsureSource(voiceSource, loop: false);
        }

        private AudioSource EnsureSource(AudioSource existing, bool loop)
        {
            if (existing != null) return existing;
            AudioSource created = gameObject.AddComponent<AudioSource>();
            created.loop = loop;
            created.playOnAwake = false;
            created.spatialBlend = 0f;
            return created;
        }

        public void SetIntroAlertDuck(bool active) => isIntroAlertDucked = active;

        public void PlayMenuMusic()
        {
            if (audioLibrary == null || bgmSource == null) return;
            SwitchMusicClip(audioLibrary.menuMusicClip);
        }

        public void PlayBGM()
        {
            if (audioLibrary == null || bgmSource == null) return;
            SwitchMusicClip(audioLibrary.bgmClip);
        }

        public void PlayEndMusic()
        {
            if (audioLibrary == null || bgmSource == null) return;
            SwitchMusicClip(audioLibrary.endMusicClip);
        }

        public void StopBGM()
        {
            hasPendingTrackSwitch = false;
            pendingBgmClip = null;
            if (bgmSource != null && bgmSource.isPlaying) bgmSource.Stop();
        }

        private void SwitchMusicClip(AudioClip nextClip)
        {
            if (bgmSource == null) return;

            if (nextClip == null)
            {
                if (bgmSource.isPlaying)
                {
                    pendingBgmClip = null;
                    hasPendingTrackSwitch = true;
                }
                return;
            }

            if (hasPendingTrackSwitch && pendingBgmClip == nextClip) return;
            if (!hasPendingTrackSwitch && bgmSource.clip == nextClip && bgmSource.isPlaying) return;

            if (!bgmSource.isPlaying || bgmSource.clip == null)
            {
                hasPendingTrackSwitch = false;
                pendingBgmClip = null;
                bgmSource.clip = nextClip;
                bgmTrackFade = 0f;
                bgmSource.volume = 0f;
                bgmSource.Play();
                return;
            }

            pendingBgmClip = nextClip;
            hasPendingTrackSwitch = true;
        }

        public float PlayIntroVoice()
        {
            if (audioLibrary == null || voiceSource == null || audioLibrary.introVoiceClip == null) return 0f;

            voiceSource.Stop();
            voiceSource.clip = audioLibrary.introVoiceClip;
            voiceSource.volume = Mathf.Clamp01(audioLibrary.voiceVolume * audioLibrary.masterVolume);
            voiceSource.pitch = 1f;
            voiceSource.Play();
            return audioLibrary.introVoiceClip.length;
        }

        public void StopIntroVoice()
        {
            if (voiceSource != null && voiceSource.isPlaying) voiceSource.Stop();
        }

        public void GetVoiceSpectrumBarLevels(float[] outputBars)
        {
            if (outputBars == null || outputBars.Length == 0) return;

            if (!IsVoicePlaying)
            {
                for (int i = 0; i < outputBars.Length; i++) outputBars[i] = 0f;
                return;
            }

            voiceSource.GetOutputData(voiceSampleBuffer, 0);
            int barCount = outputBars.Length;
            int samplesPerBar = Mathf.Max(1, voiceSampleBuffer.Length / barCount);

            for (int b = 0; b < barCount; b++)
            {
                int start = b * samplesPerBar;
                float sumSq = 0f;
                for (int s = 0; s < samplesPerBar && start + s < voiceSampleBuffer.Length; s++)
                {
                    float sample = voiceSampleBuffer[start + s];
                    sumSq += sample * sample;
                }

                float rms = Mathf.Sqrt(sumSq / samplesPerBar);
                float centerWeight = 0.65f + 0.35f * Mathf.Sin(((b + 0.5f) / barCount) * Mathf.PI);
                outputBars[b] = Mathf.Clamp01(rms * 6.5f * centerWeight);
            }
        }

        public void PlayWeaponShoot(float pitchOffset = 0f) =>
            PlaySlot("weaponShoot", audioLibrary != null ? audioLibrary.weaponShoot : default, pitchOffset);

        public void PlayEnemyDeath() =>
            PlaySlot("enemyDeath", audioLibrary != null ? audioLibrary.enemyDeath : default);

        public void PlayXPPickup()
        {
            if (audioLibrary == null) return;
            float streakBoost = Mathf.Min(0.28f, xpStreakCount * 0.025f);
            xpStreakCount++;
            xpStreakTimer = 0.45f;
            PlaySlot("xpPickup", audioLibrary.xpPickup, streakBoost);
        }

        public void PlayHealPickup()
        {
            if (audioLibrary == null) return;
            SoundSlot slot = audioLibrary.healPickup;
            if (slot.clip == null) slot.clip = audioLibrary.xpPickup.clip;
            PlaySlot("healPickup", slot);
        }

        public void PlayPlayerHurt() =>
            PlaySlot("playerHurt", audioLibrary != null ? audioLibrary.playerHurt : default);

        public void PlayPlayerDeath() =>
            PlaySlot("playerDeath", audioLibrary != null ? audioLibrary.playerDeath : default);

        public void PlayWarningAlert() =>
            PlaySlot("warningAlert", audioLibrary != null ? audioLibrary.warningAlert : default);

        public void PlayUIClick()
        {
            if (audioLibrary == null) return;
            PlaySlotOnSource(uiSfxSource, "uiClick", audioLibrary.uiClick);
        }

        public void PlayAbilityEggDrop() => PlayAbilityClip("abilityEggDrop", audioLibrary != null ? audioLibrary.xpPickup.clip : null, abilityEggDropPitch);
        public void PlayAbilityExplosion() => PlayAbilityClip("abilityExplosion", audioLibrary != null ? audioLibrary.playerDeath.clip : null, abilityExplosionPitch);
        public void PlayAbilityLaser() => PlayAbilityClip("abilityLaser", audioLibrary != null ? audioLibrary.weaponShoot.clip : null, abilityLaserPitch);
        public void PlayAbilityShooterOrb() => PlayAbilityClip("abilityShooterOrb", audioLibrary != null ? audioLibrary.weaponShoot.clip : null, abilityShooterOrbPitch);

        private void PlayAbilityClip(string key, AudioClip clip, float pitch)
        {
            if (audioLibrary == null || clip == null) return;
            SoundSlot slot = new SoundSlot
            {
                clip = clip,
                volume = abilitySfxVolume,
                pitchMin = pitch,
                pitchMax = pitch,
                minInterval = 0.04f
            };
            PlaySlot(key, slot);
        }

        public void PlayUpgradeSelect()
        {
            if (audioLibrary == null) return;
            SoundSlot slot = audioLibrary.upgradeSelect;
            if (slot.clip == null)
            {
                // Keep Collect.ogg pitched up slightly for rewarding upgrade picks when no dedicated clip is assigned
                slot.clip = audioLibrary.xpPickup.clip;
                slot.pitchMin = 1.16f;
                slot.pitchMax = 1.2f;
            }
            PlaySlotOnSource(uiSfxSource, "upgradeSelect", slot);
        }

        private void PlaySlot(string key, SoundSlot slot, float pitchOffset = 0f) =>
            PlaySlotOnSource(sfxSource, key, slot, pitchOffset);

        private void PlaySlotOnSource(AudioSource targetSource, string key, SoundSlot slot, float pitchOffset = 0f)
        {
            if (audioLibrary == null || targetSource == null || slot.clip == null) return;

            float now = Time.unscaledTime;
            if (slot.minInterval > 0f && lastPlayTimes.TryGetValue(key, out float lastTime) && now - lastTime < slot.minInterval)
            {
                return;
            }

            lastPlayTimes[key] = now;

            float minPitch = Mathf.Min(slot.pitchMin, slot.pitchMax);
            float maxPitch = Mathf.Max(slot.pitchMin, slot.pitchMax);
            targetSource.pitch = Mathf.Clamp(Random.Range(minPitch, maxPitch) + pitchOffset, 0.5f, 2f);

            float finalVolume = Mathf.Clamp01(slot.volume * audioLibrary.sfxVolume * audioLibrary.masterVolume);
            targetSource.PlayOneShot(slot.clip, finalVolume);
        }
    }
}
