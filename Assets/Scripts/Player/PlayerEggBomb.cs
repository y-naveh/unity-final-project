using System.Collections.Generic;
using UnityEngine;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;
using ArenaSurvivor.Enemies;

namespace ArenaSurvivor.Player
{
    public class PlayerEggBomb : MonoBehaviour
    {
        public static readonly List<PlayerEggBomb> ActiveBombs = new List<PlayerEggBomb>(16);

        [Header("Visual References")]
        [SerializeField] private SpriteRenderer eggRenderer;
        [SerializeField] private SpriteRenderer fillCircleRenderer;
        [SerializeField] private LineRenderer boundaryRingRenderer;
        [SerializeField] private GameObject explosionVfxPrefab;

        [Header("Ring Quality")]
        [Range(24, 96)] [SerializeField] private int ringSegments = 48;
        [Range(0.02f, 0.2f)] [SerializeField] private float ringLineWidth = 0.07f;

        private readonly List<EnemyBase> damageBuffer = new List<EnemyBase>(32);

        private float fuseDuration = 1.1f;
        private float elapsed;
        private float explosionRadius = 3.6f;
        private float explosionDamage = 135f;
        private Color aoeColor = new Color(0.18f, 0.88f, 1f, 0.34f);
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
                boundaryRingRenderer.sortingOrder = 4;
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
            if (!ActiveBombs.Contains(this)) ActiveBombs.Add(this);
        }

        private void OnDisable()
        {
            ActiveBombs.Remove(this);
        }

        public void Initialize(float fuseSeconds, float radius, float damage, Color areaColor, Color eggTint)
        {
            fuseDuration = Mathf.Max(0.2f, fuseSeconds);
            explosionRadius = Mathf.Max(0.5f, radius);
            explosionDamage = Mathf.Max(1f, damage);
            aoeColor = areaColor;
            elapsed = 0f;
            detonated = false;

            if (eggRenderer != null)
            {
                eggRenderer.sortingOrder = 9;
                eggRenderer.color = eggTint;
                eggRenderer.transform.localScale = baseEggScale;
            }

            if (fillCircleRenderer != null)
            {
                fillCircleRenderer.color = aoeColor;
                fillCircleRenderer.sortingOrder = 3;
                fillCircleRenderer.transform.localScale = Vector3.zero;
            }

            BuildBoundaryRing();
        }

        private void BuildBoundaryRing()
        {
            if (boundaryRingRenderer == null) return;

            int count = Mathf.Clamp(ringSegments, 24, 96);
            boundaryRingRenderer.positionCount = count;
            boundaryRingRenderer.startWidth = ringLineWidth;
            boundaryRingRenderer.endWidth = ringLineWidth;

            Color ringCol = new Color(aoeColor.r, aoeColor.g, aoeColor.b, 0.92f);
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

            if (fillCircleRenderer != null)
            {
                float diameter = explosionRadius * 2f * progress;
                fillCircleRenderer.transform.localScale = new Vector3(diameter, diameter, 1f);
            }

            if (elapsed >= fuseDuration) Detonate();
        }

        private void Detonate()
        {
            if (detonated) return;
            detonated = true;

            ApplyEnemyAreaDamage();
            SpawnExplosionVisual();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayAbilityExplosion();

            Destroy(gameObject);
        }

        private void ApplyEnemyAreaDamage()
        {
            // Snapshot active enemies first because lethal AoE hits remove enemies from ActiveEnemies immediately
            damageBuffer.Clear();
            Vector2 center = transform.position;
            for (int i = 0; i < EnemyBase.ActiveEnemies.Count; i++)
            {
                EnemyBase enemy = EnemyBase.ActiveEnemies[i];
                if (enemy == null || !enemy.IsAlive) continue;

                float hitRange = explosionRadius + (enemy.Data != null ? enemy.Data.colliderRadius : 0.45f);
                if (Vector2.Distance(center, enemy.transform.position) <= hitRange)
                {
                    damageBuffer.Add(enemy);
                }
            }

            for (int i = 0; i < damageBuffer.Count; i++)
            {
                if (damageBuffer[i] != null && damageBuffer[i].IsAlive)
                {
                    damageBuffer[i].TakeDamage(explosionDamage);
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

        public static void ClearAllBombs()
        {
            for (int i = ActiveBombs.Count - 1; i >= 0; i--)
            {
                PlayerEggBomb bomb = ActiveBombs[i];
                if (bomb == null) continue;

                bomb.detonated = true;
                bomb.gameObject.SetActive(false);
                Destroy(bomb.gameObject);
            }
            ActiveBombs.Clear();
        }
    }
}
