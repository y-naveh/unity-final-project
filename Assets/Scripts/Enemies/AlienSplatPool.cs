using System.Collections.Generic;
using UnityEngine;
using ArenaSurvivor.Core;

namespace ArenaSurvivor.Enemies
{
    public class AlienSplatPool : MonoBehaviour
    {
        public static AlienSplatPool Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance() => Instance = null;

        [Header("Assets")]
        [SerializeField] private AlienDeathSplat splatPrefab;
        [SerializeField] private Sprite[] splatFrames = new Sprite[4];

        [Space]
        [Header("Pool & Animation")]
        [Tooltip("Maximum persistent splats on the deck; oldest splat is recycled smoothly when full.")]
        [Range(10, 200)] [SerializeField] private int maxActiveSplats = 80;
        [Range(4f, 30f)] [SerializeField] private float animationFps = 14f;
        [Tooltip("If true, clears accumulated slime splats between waves.")]
        [SerializeField] private bool clearSplatsBetweenWaves = true;

        [Space]
        [Header("Visual Variation")]
        [Range(0.2f, 1f)] [SerializeField] private float splatAlpha = 0.78f;
        [Range(0.5f, 1.5f)] [SerializeField] private float minScale = 0.88f;
        [Range(0.5f, 1.8f)] [SerializeField] private float maxScale = 1.12f;
        [Tooltip("Sorting order above ArenaFloor (-100) and below RangeIndicator (-20), pickups (6+), and characters (10+).")]
        [SerializeField] private int sortingOrder = -30;

        private readonly Queue<AlienDeathSplat> activeQueue = new Queue<AlienDeathSplat>(80);
        private readonly Queue<AlienDeathSplat> inactiveQueue = new Queue<AlienDeathSplat>(80);
        private int createdCount;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnValidate()
        {
            maxActiveSplats = Mathf.Clamp(maxActiveSplats, 10, 200);
            animationFps = Mathf.Max(1f, animationFps);
            minScale = Mathf.Max(0.1f, minScale);
            maxScale = Mathf.Max(minScale, maxScale);
            splatAlpha = Mathf.Clamp01(splatAlpha);
        }

        private void OnEnable()
        {
            GameEvents.OnWaveEnded += HandleWaveEnded;
            GameEvents.OnWaveStarted += HandleWaveStarted;
        }

        private void OnDisable()
        {
            GameEvents.OnWaveEnded -= HandleWaveEnded;
            GameEvents.OnWaveStarted -= HandleWaveStarted;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void HandleWaveEnded(int completedWave)
        {
            if (clearSplatsBetweenWaves) ClearAllSplats();
        }

        private void HandleWaveStarted(int waveNumber, bool isChallengeWave, float duration)
        {
            if (clearSplatsBetweenWaves) ClearAllSplats();
        }

        public static void TrySpawnSplat(Vector3 position)
        {
            if (Instance != null) Instance.SpawnSplat(position);
        }

        public static void ClearAllActiveSplats()
        {
            if (Instance != null) Instance.ClearAllSplats();
        }

        public void SpawnSplat(Vector3 position)
        {
            if (splatPrefab == null || splatFrames == null || splatFrames.Length == 0) return;

            AlienDeathSplat splat = AcquireSplat();
            if (splat == null) return;

            activeQueue.Enqueue(splat);
            float scale = Random.Range(minScale, Mathf.Max(minScale, maxScale));
            bool flipX = Random.value >= 0.5f;
            splat.Play(position, splatFrames, animationFps, splatAlpha, scale, flipX, sortingOrder);
        }

        public void ClearAllSplats()
        {
            while (activeQueue.Count > 0)
            {
                AlienDeathSplat splat = activeQueue.Dequeue();
                if (splat == null) continue;
                splat.Hide();
                inactiveQueue.Enqueue(splat);
            }
        }

        private AlienDeathSplat AcquireSplat()
        {
            int capacity = Mathf.Max(1, maxActiveSplats);

            while (activeQueue.Count >= capacity)
            {
                AlienDeathSplat oldest = activeQueue.Dequeue();
                if (oldest != null) return oldest;
            }

            while (inactiveQueue.Count > 0)
            {
                AlienDeathSplat pooled = inactiveQueue.Dequeue();
                if (pooled != null) return pooled;
            }

            AlienDeathSplat created = Instantiate(splatPrefab, transform);
            created.name = $"AlienSplat_{createdCount++:00}";
            return created;
        }
    }
}
