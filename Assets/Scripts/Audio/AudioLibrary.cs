using System;
using UnityEngine;

namespace ArenaSurvivor.Audio
{
    [Serializable]
    public struct SoundSlot
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume;
        [Range(0.5f, 1.5f)] public float pitchMin;
        [Range(0.5f, 1.5f)] public float pitchMax;
        [Range(0f, 0.5f)] public float minInterval;

        public static SoundSlot CreateDefault(float volume = 0.7f, float pitchMin = 0.94f, float pitchMax = 1.06f, float minInterval = 0.03f)
        {
            return new SoundSlot
            {
                clip = null,
                volume = volume,
                pitchMin = pitchMin,
                pitchMax = pitchMax,
                minInterval = minInterval
            };
        }
    }

    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "Arena Survivor/Audio Library", order = 6)]
    public class AudioLibrary : ScriptableObject
    {
        [Header("Volumes")]
        [Range(0f, 1f)] public float masterVolume = 0.85f;
        [Range(0f, 1f)] public float bgmVolume = 0.45f;
        [Range(0f, 1f)] public float sfxVolume = 0.8f;
        [Range(0f, 1f)] public float voiceVolume = 1f;
        [Tooltip("BGM volume multiplier while the intro voice transmission is playing.")]
        [Range(0.05f, 1f)] public float bgmDuckMultiplier = 0.25f;

        [Header("Music & Voice")]
        [Tooltip("Looping background music played on the Start and How to Play screens.")]
        public AudioClip menuMusicClip;
        [Tooltip("Looping background music played during active arena runs.")]
        public AudioClip bgmClip;
        [Tooltip("Looping background music played on both Game Over and Victory screens.")]
        public AudioClip endMusicClip;
        [Tooltip("Survivor distress voiceover clip played during the computer intro.")]
        public AudioClip introVoiceClip;

        [Header("Combat & Weapon SFX")]
        public SoundSlot weaponShoot = SoundSlot.CreateDefault(0.4f, 0.76f, 0.84f, 0.04f);
        public SoundSlot enemyHit = SoundSlot.CreateDefault(0.45f, 0.9f, 1.15f, 0.035f);
        public SoundSlot enemyDeath = SoundSlot.CreateDefault(0.4f, 0.9f, 1.15f, 0.045f);
        public SoundSlot playerHurt = SoundSlot.CreateDefault(0.9f, 0.95f, 1.05f, 0.1f);
        public SoundSlot playerDeath = SoundSlot.CreateDefault(0.95f, 0.98f, 1.02f, 0.15f);

        [Header("Enemy Ability SFX")]
        public SoundSlot enemyDash = SoundSlot.CreateDefault(0.65f, 0.92f, 1.08f, 0.08f);
        public SoundSlot laserCharge = SoundSlot.CreateDefault(0.55f, 0.95f, 1.05f, 0.12f);
        public SoundSlot laserFire = SoundSlot.CreateDefault(0.8f, 0.94f, 1.06f, 0.08f);
        public SoundSlot eggExplosion = SoundSlot.CreateDefault(0.85f, 0.88f, 1.06f, 0.06f);

        [Header("Progression & UI SFX")]
        public SoundSlot xpPickup = SoundSlot.CreateDefault(0.5f, 0.95f, 1.12f, 0.035f);
        public SoundSlot healPickup = SoundSlot.CreateDefault(0.65f, 0.96f, 1.06f, 0.08f);
        public SoundSlot levelUp = SoundSlot.CreateDefault(0.85f, 1f, 1f, 0.15f);
        public SoundSlot waveClear = SoundSlot.CreateDefault(0.85f, 1f, 1f, 0.2f);
        public SoundSlot warningAlert = SoundSlot.CreateDefault(0.85f, 1f, 1f, 0.2f);
        public SoundSlot victoryFanfare = SoundSlot.CreateDefault(0.9f, 1f, 1f, 0.2f);
        public SoundSlot uiClick = SoundSlot.CreateDefault(0.78f, 0.97f, 1.03f, 0.03f);
        public SoundSlot upgradeSelect = SoundSlot.CreateDefault(0.65f, 1.16f, 1.2f, 0.04f);
    }
}
