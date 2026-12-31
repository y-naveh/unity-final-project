using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;
using ArenaSurvivor.Player;

namespace ArenaSurvivor.Pickups
{
    [RequireComponent(typeof(Collider2D))]
    public class Pickup : MonoBehaviour
    {
        public static readonly List<Pickup> ActivePickups = new List<Pickup>(128);

        private const float FullHealthEpsilon = 0.01f;
        private const float MinBlinkDurationFloor = 0.25f;
        private const float MinBlinkIntervalFloor = 0.04f;
        private const float DefaultVisualScale = 0.52f;

        [Header("References")]
        [FormerlySerializedAs("defaultData")]
        [SerializeField] private PickupData pickupData;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Collider2D triggerCollider;

        [Space]
        [Header("Magnet & Blink Feel")]
        [Range(0.5f, 12f)] [SerializeField] private float pullAccelerationRate = 4f;
        [Range(0.1f, 1f)] [SerializeField] private float minPullSpeedFraction = 0.45f;
        [Range(0.05f, 0.8f)] [SerializeField] private float blinkDimAlpha = 0.22f;

        [Space]
        [Header("Fallback Defaults (Used If Config Missing)")]
        [Range(0f, 60f)] [SerializeField] private float defaultPickupLifetime = 12f;
        [Range(0.5f, 10f)] [SerializeField] private float defaultBlinkDuration = 3f;
        [Range(0.04f, 0.5f)] [SerializeField] private float defaultBlinkInterval = 0.14f;
        [Range(0.5f, 8f)] [SerializeField] private float defaultPickupRadius = 1.6f;
        [Range(0.2f, 2f)] [SerializeField] private float defaultCollectDistance = 0.55f;
        [Range(4f, 30f)] [SerializeField] private float defaultPullSpeed = 12f;
        [Range(8f, 45f)] [SerializeField] private float defaultWaveEndMagnetSpeed = 24f;

        private PickupData data;
        private int amount = 1;
        private float lifetime;
        private float blinkDuration;
        private float blinkInterval;
        private float age;
        private float blinkTimer;
        private bool isBlinkDimmed;
        private bool collectAtFullHP;
        private Transform playerTarget;
        private PlayerXP cachedPlayerXP;
        private PlayerHealth cachedPlayerHealth;
        private bool isInitialized;
        private bool isPulling;
        private bool isWaveEndMagnetized;
        private bool collected;
        private float pullAcceleration;

        public PickupType Type
        {
            get
            {
                PickupData activeData = data != null ? data : pickupData;
                return activeData != null ? activeData.pickupType : PickupType.XP;
            }
        }

        public static int ActiveXPCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < ActivePickups.Count; i++)
                {
                    if (ActivePickups[i] != null && ActivePickups[i].Type == PickupType.XP) count++;
                }
                return count;
            }
        }

        private void Awake()
        {
            CacheComponents();
            if (triggerCollider != null) triggerCollider.isTrigger = true;
            if (pickupData != null)
            {
                data = pickupData;
                amount = Mathf.Max(1, pickupData.defaultAmount);
                ApplyVisuals();
            }
        }

        private void Start()
        {
            if (!isInitialized && pickupData != null)
            {
                Initialize(targetPlayer: null);
            }
        }

        private void OnValidate()
        {
            CacheComponents();
            pullAccelerationRate = Mathf.Clamp(pullAccelerationRate, 0.5f, 12f);
            minPullSpeedFraction = Mathf.Clamp(minPullSpeedFraction, 0.1f, 1f);
            blinkDimAlpha = Mathf.Clamp(blinkDimAlpha, 0.05f, 0.8f);
            defaultPickupLifetime = Mathf.Clamp(defaultPickupLifetime, 0f, 60f);
            defaultBlinkDuration = Mathf.Clamp(defaultBlinkDuration, 0.5f, 10f);
            defaultBlinkInterval = Mathf.Clamp(defaultBlinkInterval, 0.04f, 0.5f);
            defaultPickupRadius = Mathf.Clamp(defaultPickupRadius, 0.5f, 8f);
            defaultCollectDistance = Mathf.Clamp(defaultCollectDistance, 0.2f, 2f);
            defaultPullSpeed = Mathf.Clamp(defaultPullSpeed, 4f, 30f);
            defaultWaveEndMagnetSpeed = Mathf.Clamp(defaultWaveEndMagnetSpeed, 8f, 45f);
        }

        private void CacheComponents()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (triggerCollider == null) triggerCollider = GetComponent<Collider2D>();
        }

        private void OnEnable()
        {
            if (!ActivePickups.Contains(this)) ActivePickups.Add(this);
        }

        private void OnDisable()
        {
            ActivePickups.Remove(this);
        }

        public void Initialize(Transform targetPlayer, int overrideAmount = -1)
        {
            Initialize(pickupData, overrideAmount, targetPlayer);
        }

        public void Initialize(PickupData overrideData, int overrideAmount, Transform targetPlayer)
        {
            data = overrideData != null ? overrideData : pickupData;
            int baseAmount = data != null ? data.defaultAmount : 1;
            amount = Mathf.Max(1, overrideAmount > 0 ? overrideAmount : baseAmount);

            ApplyBalanceTimers();
            ResolvePlayerTarget(targetPlayer);
            ResetRuntimeState();
            ApplyVisuals();
            isInitialized = true;
        }

        private void ApplyBalanceTimers()
        {
            GameBalanceConfig balance = GameManager.Instance != null ? GameManager.Instance.BalanceConfig : null;
            lifetime = balance != null ? Mathf.Max(0f, balance.pickupLifetime) : defaultPickupLifetime;
            blinkDuration = balance != null ? Mathf.Max(MinBlinkDurationFloor, balance.pickupBlinkDuration) : defaultBlinkDuration;
            blinkInterval = balance != null ? Mathf.Max(MinBlinkIntervalFloor, balance.pickupBlinkInterval) : defaultBlinkInterval;
            collectAtFullHP = balance != null && balance.collectHealthCrystalAtFullHP;
        }

        private void ResolvePlayerTarget(Transform targetPlayer)
        {
            playerTarget = targetPlayer;
            if (playerTarget == null)
            {
                PlayerController controller = FindFirstObjectByType<PlayerController>();
                if (controller != null) playerTarget = controller.transform;
            }

            cachedPlayerXP = playerTarget != null ? playerTarget.GetComponent<PlayerXP>() : null;
            cachedPlayerHealth = playerTarget != null ? playerTarget.GetComponent<PlayerHealth>() : null;
        }

        private void ResetRuntimeState()
        {
            age = 0f;
            blinkTimer = 0f;
            isBlinkDimmed = false;
            isPulling = false;
            isWaveEndMagnetized = false;
            collected = false;
            pullAcceleration = 0f;
        }

        private void ApplyVisuals()
        {
            if (spriteRenderer != null && data != null)
            {
                if (data.sprite != null) spriteRenderer.sprite = data.sprite;
                spriteRenderer.sortingOrder = data.sortingOrder;
            }

            RestoreFullVisibility();
            float visualScale = data != null ? data.scale : DefaultVisualScale;
            transform.localScale = Vector3.one * visualScale;
        }

        public void MagnetizeToPlayer()
        {
            if (collected) return;
            isWaveEndMagnetized = true;
            isPulling = true;
            RestoreFullVisibility();
        }

        private void Update()
        {
            if (collected) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            float dt = Time.deltaTime;
            if (!TickLifetime(dt)) return;
            if (!CanPlayerCollect()) return;

            PullTowardPlayer(dt);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || other == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            if (!other.CompareTag(Tags.Player)) return;

            if (playerTarget == null) ResolvePlayerTarget(other.transform);
            if (!CanPlayerCollect()) return;

            Collect();
        }

        private bool TickLifetime(float dt)
        {
            if (isPulling || isWaveEndMagnetized || lifetime <= 0f) return true;

            age += dt;
            float remaining = lifetime - age;
            if (remaining <= 0f)
            {
                Destroy(gameObject);
                return false;
            }

            UpdateDespawnBlink(remaining, dt);
            return true;
        }

        private bool CanPlayerCollect()
        {
            if (playerTarget == null) return false;
            if (Type != PickupType.Health) return true;

            if (cachedPlayerHealth == null) cachedPlayerHealth = playerTarget.GetComponent<PlayerHealth>();
            if (cachedPlayerHealth == null || cachedPlayerHealth.IsDead) return false;

            // Leave health pickups on the deck when the player is at full HP unless full-HP collection is enabled
            bool needsHealing = cachedPlayerHealth.CurrentHealth < cachedPlayerHealth.MaxHealth - FullHealthEpsilon;
            if (!collectAtFullHP && !needsHealing)
            {
                isPulling = false;
                pullAcceleration = 0f;
                return false;
            }

            return true;
        }

        private void PullTowardPlayer(float dt)
        {
            float pickupRadius = cachedPlayerXP != null ? cachedPlayerXP.PickupRadius : defaultPickupRadius;
            float collectDist = cachedPlayerXP != null ? cachedPlayerXP.CollectDistance : defaultCollectDistance;

            Vector2 toPlayer = (Vector2)playerTarget.position - (Vector2)transform.position;
            float dist = toPlayer.magnitude;

            if (!isPulling && dist <= pickupRadius)
            {
                isPulling = true;
                RestoreFullVisibility();
            }
            if (!isPulling) return;

            GameBalanceConfig balance = GameManager.Instance != null ? GameManager.Instance.BalanceConfig : null;
            float targetSpeed = isWaveEndMagnetized
                ? (balance != null ? balance.waveEndMagnetSpeed : defaultWaveEndMagnetSpeed)
                : (balance != null ? balance.normalOrbPullSpeed : defaultPullSpeed);

            pullAcceleration = Mathf.Min(targetSpeed, pullAcceleration + targetSpeed * pullAccelerationRate * dt);
            float step = Mathf.Max(targetSpeed * minPullSpeedFraction, pullAcceleration) * dt;

            if (dist <= collectDist || step >= dist)
            {
                Collect();
                return;
            }

            transform.position += (Vector3)(toPlayer.normalized * step);
        }

        private void UpdateDespawnBlink(float remaining, float dt)
        {
            if (spriteRenderer == null || remaining > blinkDuration) return;

            blinkTimer += dt;
            if (blinkTimer < blinkInterval) return;

            blinkTimer -= blinkInterval;
            isBlinkDimmed = !isBlinkDimmed;

            Color baseTint = data != null ? data.tintColor : Color.white;
            Color c = baseTint;
            c.a = isBlinkDimmed ? baseTint.a * blinkDimAlpha : baseTint.a;
            spriteRenderer.color = c;
        }

        private void RestoreFullVisibility()
        {
            isBlinkDimmed = false;
            blinkTimer = 0f;
            if (spriteRenderer != null) spriteRenderer.color = data != null ? data.tintColor : Color.white;
        }

        private void Collect()
        {
            if (collected) return;
            collected = true;

            switch (Type)
            {
                case PickupType.XP:
                    CollectXP();
                    break;
                case PickupType.Health:
                    CollectHealth();
                    break;
            }

            Destroy(gameObject);
        }

        private void CollectXP()
        {
            if (cachedPlayerXP == null && playerTarget != null) cachedPlayerXP = playerTarget.GetComponent<PlayerXP>();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayXPPickup();
            if (cachedPlayerXP != null) cachedPlayerXP.AddXP(amount);
        }

        private void CollectHealth()
        {
            if (cachedPlayerHealth == null && playerTarget != null) cachedPlayerHealth = playerTarget.GetComponent<PlayerHealth>();
            if (cachedPlayerHealth != null && !cachedPlayerHealth.IsDead) cachedPlayerHealth.Heal(amount);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayHealPickup();
        }

        public static void MagnetizeAllXPToPlayer()
        {
            for (int i = 0; i < ActivePickups.Count; i++)
            {
                Pickup pickup = ActivePickups[i];
                if (pickup != null && pickup.Type == PickupType.XP) pickup.MagnetizeToPlayer();
            }
        }

        public static void ClearPickups(PickupType pickupType)
        {
            for (int i = ActivePickups.Count - 1; i >= 0; i--)
            {
                Pickup pickup = ActivePickups[i];
                if (pickup == null || pickup.Type != pickupType) continue;

                // Deactivate immediately so cleared pickups cannot trigger or count before end-of-frame Destroy
                pickup.collected = true;
                pickup.gameObject.SetActive(false);
                Destroy(pickup.gameObject);
            }
        }

        public static void ClearAllPickups()
        {
            for (int i = ActivePickups.Count - 1; i >= 0; i--)
            {
                Pickup pickup = ActivePickups[i];
                if (pickup == null) continue;

                pickup.collected = true;
                pickup.gameObject.SetActive(false);
                Destroy(pickup.gameObject);
            }
            ActivePickups.Clear();
        }
    }
}
