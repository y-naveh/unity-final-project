using System.Collections.Generic;
using UnityEngine;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;
using ArenaSurvivor.Player;

namespace ArenaSurvivor.Pickups
{
    /// <summary>
    /// Red hull-repair pickup dropped occasionally by enemies.
    /// Despawns via scaled Time.deltaTime with a warning blink, pausing expiration while pulled toward the player.
    /// </summary>
    public class HealthCrystal : MonoBehaviour
    {
        public static readonly List<HealthCrystal> ActiveCrystals = new List<HealthCrystal>(32);

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Color crystalColor = Color.white;
        [Range(0.15f, 1.2f)] [SerializeField] private float baseScale = 0.56f;

        [Space]
        [Header("Magnet & Blink Feel")]
        [Range(0.5f, 12f)] [SerializeField] private float pullAccelerationRate = 4f;
        [Range(0.1f, 1f)] [SerializeField] private float minPullSpeedFraction = 0.45f;
        [Range(0.05f, 0.8f)] [SerializeField] private float blinkDimAlpha = 0.22f;

        [Space]
        [Header("Pickup Despawn (Fallback Defaults)")]
        [Range(0f, 60f)] [SerializeField] private float defaultPickupLifetime = 12f;
        [Range(0.5f, 10f)] [SerializeField] private float defaultBlinkDuration = 3f;
        [Range(0.04f, 0.5f)] [SerializeField] private float defaultBlinkInterval = 0.14f;

        private float healAmount = 15f;
        private float lifetime = 12f;
        private float blinkDuration = 3f;
        private float blinkInterval = 0.14f;
        private float age;
        private float blinkTimer;
        private bool isBlinkDimmed;
        private bool collectAtFullHP;
        private Transform playerTarget;
        private PlayerHealth cachedPlayerHealth;
        private PlayerXP cachedPlayerXP;
        private bool isPulling;
        private float pullAcceleration;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void OnValidate()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            baseScale = Mathf.Clamp(baseScale, 0.15f, 1.2f);
            defaultPickupLifetime = Mathf.Clamp(defaultPickupLifetime, 0f, 60f);
            defaultBlinkDuration = Mathf.Clamp(defaultBlinkDuration, 0.5f, 10f);
            defaultBlinkInterval = Mathf.Clamp(defaultBlinkInterval, 0.04f, 0.5f);
            pullAccelerationRate = Mathf.Clamp(pullAccelerationRate, 0.5f, 12f);
            minPullSpeedFraction = Mathf.Clamp(minPullSpeedFraction, 0.1f, 1f);
            blinkDimAlpha = Mathf.Clamp(blinkDimAlpha, 0.05f, 0.8f);
        }

        private void OnEnable()
        {
            if (!ActiveCrystals.Contains(this)) ActiveCrystals.Add(this);
        }

        private void OnDisable()
        {
            ActiveCrystals.Remove(this);
        }

        /// <summary>Configures heal value, despawn timers, full-HP pickup behavior, and target player.</summary>
        public void Initialize(
            float healValue,
            float despawnLifetime,
            float warningBlinkDuration,
            float warningBlinkInterval,
            bool allowCollectAtFullHp,
            Transform targetPlayer)
        {
            healAmount = Mathf.Max(1f, healValue);
            lifetime = Mathf.Max(0f, despawnLifetime);
            blinkDuration = Mathf.Max(0.25f, warningBlinkDuration);
            blinkInterval = Mathf.Max(0.04f, warningBlinkInterval);
            collectAtFullHP = allowCollectAtFullHp;
            age = 0f;
            blinkTimer = 0f;
            isBlinkDimmed = false;
            playerTarget = targetPlayer;
            cachedPlayerHealth = playerTarget != null ? playerTarget.GetComponent<PlayerHealth>() : null;
            cachedPlayerXP = playerTarget != null ? playerTarget.GetComponent<PlayerXP>() : null;
            isPulling = false;
            pullAcceleration = 0f;

            RestoreFullVisibility();
            if (spriteRenderer != null) spriteRenderer.sortingOrder = 7;
            transform.localScale = Vector3.one * baseScale;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            float dt = Time.deltaTime;
            if (!TickLifetime(dt)) return;
            if (!CanPlayerCollect()) return;

            PullTowardPlayer(dt);
        }

        private bool TickLifetime(float dt)
        {
            if (isPulling || lifetime <= 0f) return true;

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
            if (cachedPlayerHealth == null) cachedPlayerHealth = playerTarget.GetComponent<PlayerHealth>();
            if (cachedPlayerHealth == null || cachedPlayerHealth.IsDead) return false;

            // Leave crystal on the ground when the player is at full HP unless full-HP pickup is enabled
            bool needsHealing = cachedPlayerHealth.CurrentHealth < cachedPlayerHealth.MaxHealth - 0.01f;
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
            float pickupRadius = cachedPlayerXP != null ? cachedPlayerXP.PickupRadius : 1.6f;
            float collectDist = cachedPlayerXP != null ? cachedPlayerXP.CollectDistance : 0.55f;

            Vector2 toPlayer = (Vector2)playerTarget.position - (Vector2)transform.position;
            float dist = toPlayer.magnitude;

            if (!isPulling && dist <= pickupRadius)
            {
                isPulling = true;
                RestoreFullVisibility();
            }
            if (!isPulling) return;

            GameBalanceConfig balance = GameManager.Instance != null ? GameManager.Instance.BalanceConfig : null;
            float targetSpeed = balance != null ? balance.normalOrbPullSpeed : 12f;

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
            Color c = crystalColor;
            c.a = isBlinkDimmed ? crystalColor.a * blinkDimAlpha : crystalColor.a;
            spriteRenderer.color = c;
        }

        private void RestoreFullVisibility()
        {
            isBlinkDimmed = false;
            blinkTimer = 0f;
            if (spriteRenderer != null) spriteRenderer.color = crystalColor;
        }

        private void Collect()
        {
            if (cachedPlayerHealth != null && !cachedPlayerHealth.IsDead)
            {
                cachedPlayerHealth.Heal(healAmount);
            }
            if (AudioManager.Instance != null) AudioManager.Instance.PlayHealPickup();
            Destroy(gameObject);
        }

        /// <summary>Destroys all active health crystals cleanly.</summary>
        public static void ClearAllCrystals()
        {
            for (int i = ActiveCrystals.Count - 1; i >= 0; i--)
            {
                if (ActiveCrystals[i] != null) Destroy(ActiveCrystals[i].gameObject);
            }
            ActiveCrystals.Clear();
        }
    }
}
