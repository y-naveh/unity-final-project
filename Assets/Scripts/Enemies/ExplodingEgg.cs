using System.Collections.Generic;
using UnityEngine;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;
using ArenaSurvivor.Player;

namespace ArenaSurvivor.Enemies
{
    public enum EggOwner
    {
        Enemy,
        Player
    }

    public class ExplodingEgg : MonoBehaviour
    {
        public static readonly List<ExplodingEgg> ActiveEggs = new List<ExplodingEgg>(32);

        [Header("Visual References")]
        [SerializeField] private SpriteRenderer eggRenderer;
        [SerializeField] private SpriteRenderer fillCircleRenderer;
        [SerializeField] private LineRenderer boundaryRingRenderer;
        [SerializeField] private GameObject explosionVfxPrefab;

        [Header("Ring Quality")]
        [Range(24, 96)] [SerializeField] private int ringSegments = 48;
        [Range(0.02f, 0.2f)] [SerializeField] private float ringLineWidth = 0.06f;

        [Header("Appearance")]
        [SerializeField] private Color eggNormalColor = Color.white;

        private readonly List<EnemyBase> enemyDamageBuffer = new List<EnemyBase>(32);

        private EggOwner owner = EggOwner.Enemy;
        private float fuseDuration = 1.85f;
        private float elapsed;
        private float explosionRadius = 2.4f;
        private float explosionDamage = 18f;
        private Color warningColor = new Color(1f, 0.45f, 0.12f, 0.38f);
        private Transform playerTarget;
        private Vector3 baseEggScale = Vector3.one;
        private bool detonated;

        private void Awake()
        {
            if (eggRenderer == null) eggRenderer = GetComponent<SpriteRenderer>();
            if (eggRenderer != null) baseEggScale = eggRenderer.transform.localScale;

            if (boundaryRingRenderer != null)
            {
                boundaryRingRenderer.useWorldSpace = false;
                boundaryRingRenderer.loop = true;
                boundaryRingRenderer.sortingOrder = 3;
                boundaryRingRenderer.startWidth = ringLineWidth;
                boundaryRingRenderer.endWidth = ringLineWidth;
            }
        }

        private void OnValidate()
        {
            ringSegments = Mathf.Clamp(ringSegments, 24, 96);
            ringLineWidth = Mathf.Clamp(ringLineWidth, 0.02f, 0.2f);
        }

        private void OnEnable()
        {
            if (!ActiveEggs.Contains(this)) ActiveEggs.Add(this);
        }

        private void OnDisable()
        {
            ActiveEggs.Remove(this);
        }

        public void Initialize(
            float fuseSeconds,
            float radius,
            float damage,
            Color aoeColor,
            Color normalEggColor,
            Transform targetPlayer,
            EggOwner eggOwner = EggOwner.Enemy)
        {
            owner = eggOwner;
            fuseDuration = Mathf.Max(0.2f, fuseSeconds);
            explosionRadius = Mathf.Max(0.5f, radius);
            explosionDamage = Mathf.Max(1f, damage);
            warningColor = aoeColor;
            eggNormalColor = normalEggColor;
            playerTarget = targetPlayer;
            elapsed = 0f;
            detonated = false;

            bool isAllied = owner == EggOwner.Player;
            if (eggRenderer != null)
            {
                eggRenderer.sortingOrder = isAllied ? 9 : 8;
                eggRenderer.color = eggNormalColor;
                eggRenderer.transform.localScale = baseEggScale;
            }

            if (fillCircleRenderer != null)
            {
                fillCircleRenderer.color = warningColor;
                fillCircleRenderer.sortingOrder = isAllied ? 3 : 2;
                fillCircleRenderer.transform.localScale = Vector3.zero;
            }

            BuildBoundaryRing(isAllied);
        }

        private void BuildBoundaryRing(bool isAllied)
        {
            if (boundaryRingRenderer == null) return;

            int count = Mathf.Clamp(ringSegments, 24, 96);
            boundaryRingRenderer.sortingOrder = isAllied ? 4 : 3;
            boundaryRingRenderer.positionCount = count;
            boundaryRingRenderer.startWidth = ringLineWidth;
            boundaryRingRenderer.endWidth = ringLineWidth;

            Color ringCol = new Color(warningColor.r, warningColor.g, warningColor.b, isAllied ? 0.92f : 0.85f);
            boundaryRingRenderer.startColor = ringCol;
            boundaryRingRenderer.endColor = ringCol;

            float step = Mathf.PI * 2f / count;
            for (int i = 0; i < count; i++)
            {
                float angle = step * i;
                boundaryRingRenderer.SetPosition(i, new Vector3(Mathf.Cos(angle) * explosionRadius, Mathf.Sin(angle) * explosionRadius, 0f));
            }
        }

        private void Update()
        {
            if (detonated) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / fuseDuration);
            UpdateDangerFill(progress);

            if (elapsed >= fuseDuration) Detonate();
        }

        private void UpdateDangerFill(float progress)
        {
            if (fillCircleRenderer != null)
            {
                float diameter = explosionRadius * 2f * progress;
                fillCircleRenderer.transform.localScale = new Vector3(diameter, diameter, 1f);
            }
        }

        private void Detonate()
        {
            if (detonated) return;
            detonated = true;

            if (owner == EggOwner.Player)
            {
                ApplyEnemyAreaDamage();
                if (AudioManager.Instance != null) AudioManager.Instance.PlayAbilityExplosion();
            }
            else
            {
                ApplyPlayerAreaDamage();
            }

            SpawnExplosionVisual();
            Destroy(gameObject);
        }

        private void ApplyPlayerAreaDamage()
        {
            if (playerTarget == null) return;

            float playerRadius = playerTarget.TryGetComponent(out PlayerController controller) ? controller.ColliderRadius : 0.45f;
            if (Vector2.Distance(transform.position, playerTarget.position) <= explosionRadius + playerRadius * 0.8f &&
                playerTarget.TryGetComponent(out PlayerHealth health))
            {
                health.TakeDamage(explosionDamage);
            }
        }

        private void ApplyEnemyAreaDamage()
        {
            // Snapshot live enemies first because lethal AoE hits remove enemies from ActiveEnemies mid-loop
            enemyDamageBuffer.Clear();
            Vector2 center = transform.position;
            for (int i = 0; i < EnemyBase.ActiveEnemies.Count; i++)
            {
                EnemyBase enemy = EnemyBase.ActiveEnemies[i];
                if (enemy == null || !enemy.IsAlive) continue;

                float hitRange = explosionRadius + (enemy.Data != null ? enemy.Data.colliderRadius : 0.45f);
                if (Vector2.Distance(center, enemy.transform.position) <= hitRange)
                {
                    enemyDamageBuffer.Add(enemy);
                }
            }

            for (int i = 0; i < enemyDamageBuffer.Count; i++)
            {
                if (enemyDamageBuffer[i] != null && enemyDamageBuffer[i].IsAlive)
                {
                    enemyDamageBuffer[i].TakeDamage(explosionDamage);
                }
            }
        }

        private void SpawnExplosionVisual()
        {
            if (explosionVfxPrefab == null) return;

            GameObject instance = Instantiate(explosionVfxPrefab, transform.position, Quaternion.identity);
            if (instance.TryGetComponent(out AnimatedVFX animVfx))
            {
                animVfx.SetWorldDiameter(explosionRadius * 2f);
            }
        }

        public static void ClearAllEggs()
        {
            for (int i = ActiveEggs.Count - 1; i >= 0; i--)
            {
                ExplodingEgg egg = ActiveEggs[i];
                if (egg == null) continue;

                egg.detonated = true;
                egg.gameObject.SetActive(false);
                Destroy(egg.gameObject);
            }
            ActiveEggs.Clear();
        }
    }
}
