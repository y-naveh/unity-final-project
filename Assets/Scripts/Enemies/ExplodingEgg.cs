using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ArenaSurvivor.Core;
using ArenaSurvivor.Player;

namespace ArenaSurvivor.Enemies
{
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

        [Header("Blink Defaults")]
        [SerializeField] private Color eggNormalColor = Color.white;
        [SerializeField] private Color eggBlinkColor = new Color(1f, 0.25f, 0.2f, 1f);
        [Range(0.5f, 10f)] [SerializeField] private float eggBlinkStartFrequency = 2.5f;
        [Range(2f, 30f)] [SerializeField] private float eggBlinkEndFrequency = 14f;
        [Range(0f, 0.45f)] [SerializeField] private float eggBlinkScalePulse = 0.18f;

        private float fuseDuration = 1.85f;
        private float elapsed;
        private float explosionRadius = 2.4f;
        private float explosionDamage = 18f;
        private Color warningColor = new Color(1f, 0.45f, 0.12f, 0.38f);
        private Transform playerTarget;
        private Vector3 baseEggScale = Vector3.one;
        private bool detonated;
        private bool isBlinkOn;
        private Coroutine blinkCoroutine;

        private void Awake()
        {
            if (eggRenderer == null) eggRenderer = GetComponent<SpriteRenderer>();
            if (eggRenderer != null) baseEggScale = eggRenderer.transform.localScale;

            if (boundaryRingRenderer != null)
            {
                boundaryRingRenderer.useWorldSpace = false;
                boundaryRingRenderer.loop = true;
                boundaryRingRenderer.sortingOrder = 3;
                boundaryRingRenderer.startWidth = 0.06f;
                boundaryRingRenderer.endWidth = 0.06f;
            }
        }

        private void OnEnable()
        {
            if (!ActiveEggs.Contains(this)) ActiveEggs.Add(this);
        }

        private void OnDisable()
        {
            ActiveEggs.Remove(this);
            StopBlinkCoroutine();
        }

        public void Initialize(
            float fuseSeconds,
            float radius,
            float damage,
            Color aoeColor,
            Color normalEggColor,
            Color blinkWarningColor,
            float blinkStartFreq,
            float blinkEndFreq,
            float blinkScalePulse,
            Transform targetPlayer)
        {
            fuseDuration = Mathf.Max(0.25f, fuseSeconds);
            explosionRadius = Mathf.Max(0.5f, radius);
            explosionDamage = Mathf.Max(1f, damage);
            warningColor = aoeColor;
            eggNormalColor = normalEggColor;
            eggBlinkColor = blinkWarningColor;
            eggBlinkStartFrequency = Mathf.Max(0.5f, blinkStartFreq);
            eggBlinkEndFrequency = Mathf.Max(eggBlinkStartFrequency, blinkEndFreq);
            eggBlinkScalePulse = Mathf.Clamp(blinkScalePulse, 0f, 0.5f);
            playerTarget = targetPlayer;
            elapsed = 0f;
            detonated = false;
            isBlinkOn = false;

            if (eggRenderer != null)
            {
                eggRenderer.sortingOrder = 8;
                eggRenderer.color = eggNormalColor;
                eggRenderer.transform.localScale = baseEggScale;
            }

            if (fillCircleRenderer != null)
            {
                fillCircleRenderer.color = warningColor;
                fillCircleRenderer.sortingOrder = 2;
                fillCircleRenderer.transform.localScale = Vector3.zero;
            }

            BuildBoundaryRing();
            StopBlinkCoroutine();
            blinkCoroutine = StartCoroutine(EggBlinkRoutine());
        }

        private void BuildBoundaryRing()
        {
            if (boundaryRingRenderer == null) return;

            int count = Mathf.Clamp(ringSegments, 24, 96);
            boundaryRingRenderer.positionCount = count;

            Color ringCol = new Color(warningColor.r, warningColor.g, warningColor.b, 0.85f);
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

                Color c = warningColor;
                c.a = Mathf.Clamp(warningColor.a * (isBlinkOn ? 1.15f : 0.72f), 0.1f, 0.72f);
                fillCircleRenderer.color = c;
            }

            if (boundaryRingRenderer != null)
            {
                Color baseRing = new Color(warningColor.r, warningColor.g, warningColor.b, 0.85f);
                Color ringCol = isBlinkOn && progress > 0.55f ? Color.Lerp(baseRing, eggBlinkColor, 0.65f) : baseRing;
                boundaryRingRenderer.startColor = ringCol;
                boundaryRingRenderer.endColor = ringCol;
            }
        }

        private IEnumerator EggBlinkRoutine()
        {
            while (!detonated)
            {
                if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
                {
                    yield return null;
                    continue;
                }

                float progress = Mathf.Clamp01(elapsed / fuseDuration);
                isBlinkOn = !isBlinkOn;
                ApplyEggBlinkVisual(progress);

                float freq = Mathf.Lerp(eggBlinkStartFrequency, eggBlinkEndFrequency, progress * progress);
                yield return new WaitForSeconds(0.5f / Mathf.Max(0.5f, freq));
            }

            if (eggRenderer != null) eggRenderer.color = eggNormalColor;
            blinkCoroutine = null;
        }

        private void ApplyEggBlinkVisual(float progress)
        {
            if (eggRenderer == null) return;

            eggRenderer.color = isBlinkOn ? eggBlinkColor : eggNormalColor;
            float scaleFactor = isBlinkOn ? (1f + eggBlinkScalePulse * Mathf.Lerp(0.6f, 1.35f, progress)) : 1f;
            eggRenderer.transform.localScale = baseEggScale * scaleFactor;
        }

        private void StopBlinkCoroutine()
        {
            if (blinkCoroutine != null)
            {
                StopCoroutine(blinkCoroutine);
                blinkCoroutine = null;
            }
        }

        private void Detonate()
        {
            if (detonated) return;
            detonated = true;
            StopBlinkCoroutine();

            ApplyAreaDamage();
            SpawnExplosionVisual();

            if (GameManager.Instance != null && GameManager.Instance.BalanceConfig != null)
            {
                GameEvents.RaiseCameraShakeRequested(
                    GameManager.Instance.BalanceConfig.eggExplosionShakeIntensity,
                    GameManager.Instance.BalanceConfig.eggExplosionShakeDuration
                );
            }

            Destroy(gameObject);
        }

        private void ApplyAreaDamage()
        {
            if (playerTarget == null) return;

            float playerRadius = playerTarget.TryGetComponent(out PlayerController controller) ? controller.ColliderRadius : 0.45f;
            if (Vector2.Distance(transform.position, playerTarget.position) <= explosionRadius + playerRadius * 0.8f &&
                playerTarget.TryGetComponent(out PlayerHealth health))
            {
                health.TakeDamage(explosionDamage);
            }
        }

        private void SpawnExplosionVisual()
        {
            if (explosionVfxPrefab == null) return;

            if (explosionVfxPrefab.GetComponent<AnimatedVFX>() != null)
            {
                GameObject instance = Instantiate(explosionVfxPrefab, transform.position, Quaternion.identity);
                if (instance.TryGetComponent(out AnimatedVFX animVfx))
                {
                    animVfx.SetWorldDiameter(explosionRadius * 2f);
                }
                return;
            }

            VFXHelper.SpawnBurst(explosionVfxPrefab, transform.position, new Color(1f, 0.52f, 0.15f, 1f));
        }

        public static void ClearAllEggs()
        {
            for (int i = ActiveEggs.Count - 1; i >= 0; i--)
            {
                ExplodingEgg egg = ActiveEggs[i];
                if (egg == null) continue;

                egg.detonated = true;
                egg.StopBlinkCoroutine();
                egg.gameObject.SetActive(false);
                Destroy(egg.gameObject);
            }
            ActiveEggs.Clear();
        }
    }
}
