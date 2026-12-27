using UnityEngine;

namespace ArenaSurvivor.Core
{
    /// <summary>
    /// Simple PlayerPrefs persistence wrapper for Best Wave, Best Kills, and user audio volume settings.
    /// </summary>
    public static class SaveData
    {
        private const string BestWaveKey = "BestWave";
        private const string BestKillsKey = "BestKills";
        private const string MusicVolumeKey = "MusicVolume";
        private const string SfxVolumeKey = "SFXVolume";

        /// <summary>Loads the highest wave reached across sessions.</summary>
        public static int LoadBestWave() => Mathf.Max(0, PlayerPrefs.GetInt(BestWaveKey, 0));

        /// <summary>Updates Best Wave if <paramref name="wave"/> beats the stored record.</summary>
        public static bool TrySaveBestWave(int wave, out int updatedBest)
        {
            int currentBest = LoadBestWave();
            if (wave <= currentBest)
            {
                updatedBest = currentBest;
                return false;
            }

            updatedBest = wave;
            PlayerPrefs.SetInt(BestWaveKey, updatedBest);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>Loads the highest single-run enemy kill count across sessions.</summary>
        public static int LoadBestKills() => Mathf.Max(0, PlayerPrefs.GetInt(BestKillsKey, 0));

        /// <summary>Updates Best Kills if <paramref name="kills"/> beats the stored record.</summary>
        public static bool TrySaveBestKills(int kills, out int updatedBest)
        {
            int currentBest = LoadBestKills();
            if (kills <= currentBest)
            {
                updatedBest = currentBest;
                return false;
            }

            updatedBest = kills;
            PlayerPrefs.SetInt(BestKillsKey, updatedBest);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>Loads user Music volume slider setting in [0, 1] (default 1.0).</summary>
        public static float LoadMusicVolume() => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 1f));

        /// <summary>Updates user Music volume slider setting in [0, 1] without forcing a per-frame disk flush.</summary>
        public static void SaveMusicVolume(float volume)
        {
            PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(volume));
        }

        /// <summary>Loads user SFX volume slider setting in [0, 1] (default 1.0).</summary>
        public static float LoadSfxVolume() => Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, 1f));

        /// <summary>Updates user SFX volume slider setting in [0, 1] without forcing a per-frame disk flush.</summary>
        public static void SaveSfxVolume(float volume)
        {
            PlayerPrefs.SetFloat(SfxVolumeKey, Mathf.Clamp01(volume));
        }

        /// <summary>Flushes pending PlayerPrefs writes to disk once (e.g., on closing Pause or quitting).</summary>
        public static void Flush()
        {
            PlayerPrefs.Save();
        }
    }
}
