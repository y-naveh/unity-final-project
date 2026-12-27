using UnityEngine;

namespace ArenaSurvivor.Core
{
    /// <summary>
    /// Reusable component that instantiates and plays a ParticleSystem prefab burst at a world position
    /// and cleans it up automatically once playback completes.
    /// </summary>
    public class ParticleSpawner : MonoBehaviour
    {
        [Header("Particle Prefab")]
        [Tooltip("Primary particle burst prefab spawned when SpawnParticles is called.")]
        [SerializeField] private ParticleSystem particlePrefab;
        [Tooltip("Optional secondary burst prefab (e.g., death pop burst vs hit spark).")]
        [SerializeField] private ParticleSystem secondaryParticlePrefab;

        [Space]
        [Header("Playback Settings")]
        [SerializeField] private Color defaultTint = Color.white;
        [SerializeField] private bool overrideStartColor = true;
        [Min(0.1f)] [SerializeField] private float fallbackLifetime = 1.5f;

        private void OnValidate()
        {
            fallbackLifetime = Mathf.Max(0.1f, fallbackLifetime);
        }

        /// <summary>Spawns the primary particle burst at <paramref name="position"/> using defaultTint.</summary>
        public void SpawnParticles(Vector3 position) =>
            SpawnPrefab(particlePrefab, position, defaultTint, overrideStartColor);

        /// <summary>Spawns the primary particle burst at <paramref name="position"/> tinted with <paramref name="tintColor"/>.</summary>
        public void SpawnParticles(Vector3 position, Color tintColor) =>
            SpawnPrefab(particlePrefab, position, tintColor, applyTint: true);

        /// <summary>Spawns the secondary particle burst at <paramref name="position"/> tinted with <paramref name="tintColor"/>.</summary>
        public void SpawnSecondaryParticles(Vector3 position, Color tintColor) =>
            SpawnPrefab(secondaryParticlePrefab != null ? secondaryParticlePrefab : particlePrefab, position, tintColor, applyTint: true);

        private void SpawnPrefab(ParticleSystem prefab, Vector3 position, Color tintColor, bool applyTint)
        {
            // Skip spawning scaled-time particle jobs while gameplay is frozen (Time.timeScale == 0)
            if (prefab == null || Time.timeScale <= 0f) return;

            ParticleSystem instance = Instantiate(prefab, position, Quaternion.identity);
            var main = instance.main;
            if (applyTint) main.startColor = tintColor;
            main.stopAction = ParticleSystemStopAction.Destroy;
            instance.Play();

            if (!instance.isPlaying)
            {
                Destroy(instance.gameObject, fallbackLifetime);
            }
        }
    }
}
