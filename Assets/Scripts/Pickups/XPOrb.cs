using System.Collections.Generic;
using UnityEngine;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;
using ArenaSurvivor.Player;

namespace ArenaSurvivor.Pickups
{
    /// <summary>
    /// Blue XP salvage crystal dropped by defeated enemies.
    /// Uses scaled Time.deltaTime for despawn and pauses expiration once magnetized toward the player.
    /// </summary>
    public class XPOrb : MonoBehaviour
    {
        public static readonly List<XPOrb> ActiveOrbs = new List<XPOrb>(128);

        [Header("Visuals & Pickup Sparkle")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private ParticleSpawner particleSpawner;
        [SerializeField] private Color orbColor = Color.white;
        [SerializeField] private Color pickupSparkleColor = new Color(0.3f, 0.8f, 1f, 1f);
        [Range(0.15f, 1.2f)] [SerializeField] private float baseScale = 0.52f;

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

        private float xpValue = 5f;
        private float lifetime;
        private float blinkDuration;
        private float blinkInterval;
        private float age;
        private float blinkTimer;
        private bool isBlinkDimmed;
        private Transform playerTarget;
        private PlayerXP cachedPlayerXP;
        private bool isPulling;
        private bool isWaveEndMagnetized;
        private float pullAcceleration;

        private void Awake()
        {
            CacheComponents();
        }

        private void OnValidate()
        {
            CacheComponents();
            baseScale = Mathf.Clamp(baseScale, 0.15f, 1.2f);
            defaultPickupLifetime = Mathf.Clamp(defaultPickupLifetime, 0f, 60f);
            defaultBlinkDuration = Mathf.Clamp(defaultBlinkDuration, 0.5f, 10f);
            defaultBlinkInterval = Mathf.Clamp(defaultBlinkInterval, 0.04f, 0.5f);
            pullAccelerationRate = Mathf.Clamp(pullAccelerationRate, 0.5f, 12f);
            minPullSpeedFraction = Mathf.Clamp(minPullSpeedFraction, 0.1f, 1f);
            blinkDimAlpha = Mathf.Clamp(blinkDimAlpha, 0.05f, 0.8f);
        }

        private void CacheComponents()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (particleSpawner == null) particleSpawner = GetComponent<ParticleSpawner>();
        }

        private void OnEnable()
        {
            if (!ActiveOrbs.Contains(this)) ActiveOrbs.Add(this);
        }

        private void OnDisable()
        {
            ActiveOrbs.Remove(this);
        }

        /// <summary>Configures XP value, despawn timers from GameBalanceConfig, and target player.</summary>
        public void Initialize(float xpAmount, Transform targetPlayer)
        {
            GameBalanceConfig balance = GameManager.Instance != null ? GameManager.Instance.BalanceConfig : null;
            xpValue = Mathf.Max(1f, xpAmount);
            lifetime = balance != null ? Mathf.Max(0f, balance.pickupLifetime) : defaultPickupLifetime;
            blinkDuration = balance != null ? Mathf.Max(0.25f, balance.pickupBlinkDuration) : defaultBlinkDuration;
            blinkInterval = balance != null ? Mathf.Max(0.04f, balance.pickupBlinkInterval) : defaultBlinkInterval;

            age = 0f;
            blinkTimer = 0f;
            isBlinkDimmed = false;
            playerTarget = targetPlayer;
            cachedPlayerXP = playerTarget != null ? playerTarget.GetComponent<PlayerXP>() : null;
            isPulling = false;
            isWaveEndMagnetized = false;
            pullAcceleration = 0f;

            RestoreFullVisibility();
            if (spriteRenderer != null) spriteRenderer.sortingOrder = 6;
            transform.localScale = Vector3.one * baseScale;
        }

        /// <summary>Immediately pulls this crystal to the player and cancels despawn expiration.</summary>
        public void MagnetizeToPlayer()
        {
            isWaveEndMagnetized = true;
            isPulling = true;
            RestoreFullVisibility();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            float dt = Time.deltaTime;
            if (!TickLifetime(dt)) return;
            if (playerTarget == null) return;

            PullTowardPlayer(dt);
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
            float targetSpeed = isWaveEndMagnetized
                ? (balance != null ? balance.waveEndMagnetSpeed : 24f)
                : (balance != null ? balance.normalOrbPullSpeed : 12f);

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
            Color c = orbColor;
            c.a = isBlinkDimmed ? orbColor.a * blinkDimAlpha : orbColor.a;
            spriteRenderer.color = c;
        }

        private void RestoreFullVisibility()
        {
            isBlinkDimmed = false;
            blinkTimer = 0f;
            if (spriteRenderer != null) spriteRenderer.color = orbColor;
        }

        private void Collect()
        {
            if (cachedPlayerXP == null && playerTarget != null) cachedPlayerXP = playerTarget.GetComponent<PlayerXP>();
            if (particleSpawner != null) particleSpawner.SpawnParticles(transform.position, pickupSparkleColor);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayXPPickup();
            if (cachedPlayerXP != null) cachedPlayerXP.AddXP(xpValue);
            Destroy(gameObject);
        }

        /// <summary>Magnetizes all active XP crystals on the arena floor to the player.</summary>
        public static void MagnetizeAllToPlayer()
        {
            for (int i = 0; i < ActiveOrbs.Count; i++)
            {
                if (ActiveOrbs[i] != null) ActiveOrbs[i].MagnetizeToPlayer();
            }
        }

        /// <summary>Destroys all active XP crystals cleanly.</summary>
        public static void ClearAllOrbs()
        {
            for (int i = ActiveOrbs.Count - 1; i >= 0; i--)
            {
                if (ActiveOrbs[i] != null) Destroy(ActiveOrbs[i].gameObject);
            }
            ActiveOrbs.Clear();
        }
    }
}
