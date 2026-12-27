using System.Collections;
using UnityEngine;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;

namespace ArenaSurvivor.Player
{
    /// <summary>
    /// Player-specific health controller built on top of the shared Health component.
    /// Handles invulnerability frames, passive HP regeneration, hurt feedback, and robot breakdown on death.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private PlayerConfig playerConfig;
        [SerializeField] private GameBalanceConfig balanceConfig;

        [Space]
        [Header("Components")]
        [SerializeField] private Health health;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private PlayerDeathVisual deathVisual;
        [SerializeField] private Collider2D playerCollider;
        [SerializeField] private WeaponOrbitController weaponOrbitController;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private ParticleSpawner particleSpawner;

        public float CurrentHealth => health != null ? health.CurrentHealth : 0f;
        public float MaxHealth => health != null ? health.MaxHealth : 100f;
        public float CurrentHPRegenPerSecond { get; private set; }
        public bool IsDead => health == null || health.IsDead;
        public bool IsInvulnerable => isHurtInvulnerable || isDashInvulnerable;

        private float regenAccumulator;
        private float lastReportedHealth;
        private Color baseColor = Color.white;
        private bool isHurtInvulnerable;
        private bool isDashInvulnerable;
        private Coroutine hurtCoroutine;
        private Coroutine dashInvulnCoroutine;

        private void Awake()
        {
            CacheComponents();
            baseColor = playerConfig != null ? playerConfig.baseColor : Color.white;
        }

        private void OnValidate()
        {
            CacheComponents();
        }

        private void OnEnable()
        {
            if (health == null) health = GetComponent<Health>();
            if (health == null) return;

            health.OnHealthChanged += HandleHealthChanged;
            health.OnDamaged += HandleDamaged;
            health.OnDied += HandleDied;
        }

        private void OnDisable()
        {
            StopHurtCoroutine();
            StopDashInvulnCoroutine();
            if (health == null) return;

            health.OnHealthChanged -= HandleHealthChanged;
            health.OnDamaged -= HandleDamaged;
            health.OnDied -= HandleDied;
        }

        private void CacheComponents()
        {
            if (health == null) health = GetComponent<Health>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (deathVisual == null) deathVisual = GetComponent<PlayerDeathVisual>();
            if (playerCollider == null) playerCollider = GetComponent<Collider2D>();
            if (weaponOrbitController == null) weaponOrbitController = GetComponent<WeaponOrbitController>();
            if (playerController == null) playerController = GetComponent<PlayerController>();
            if (particleSpawner == null) particleSpawner = GetComponent<ParticleSpawner>();
        }

        /// <summary>Resets player health, regeneration, visuals, collider, and weapons for a new run.</summary>
        public void ResetHealth()
        {
            StopHurtCoroutine();
            StopDashInvulnCoroutine();
            isHurtInvulnerable = false;
            isDashInvulnerable = false;

            float startMaxHp = playerConfig != null ? playerConfig.baseMaxHealth : 100f;
            CurrentHPRegenPerSecond = playerConfig != null ? Mathf.Max(0f, playerConfig.baseHPRegenPerSecond) : 0f;
            regenAccumulator = 0f;
            baseColor = playerConfig != null ? playerConfig.baseColor : Color.white;

            if (playerCollider != null) playerCollider.enabled = true;
            if (deathVisual != null) deathVisual.ResetToLiveVisual();
            if (weaponOrbitController != null) weaponOrbitController.SetWeaponsVisible(true);

            if (spriteRenderer != null)
            {
                spriteRenderer.color = baseColor;
                spriteRenderer.enabled = true;
            }

            if (health != null)
            {
                lastReportedHealth = startMaxHp;
                health.Initialize(startMaxHp);
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            TickPassiveRegen(Time.deltaTime);
        }

        private void TickPassiveRegen(float dt)
        {
            if (IsDead || CurrentHPRegenPerSecond <= 0f || CurrentHealth >= MaxHealth)
            {
                regenAccumulator = 0f;
                return;
            }

            regenAccumulator += CurrentHPRegenPerSecond * dt;
            if (regenAccumulator < 0.05f) return;

            health.Heal(regenAccumulator);
            regenAccumulator = 0f;
        }

        /// <summary>Grants silent temporary invulnerability during a Thruster Dash so shots and lasers can be dodged.</summary>
        public void GrantDashInvulnerability(float duration)
        {
            if (IsDead || duration <= 0f || !gameObject.activeInHierarchy) return;
            StopDashInvulnCoroutine();
            dashInvulnCoroutine = StartCoroutine(DashInvulnerabilityRoutine(duration));
        }

        private IEnumerator DashInvulnerabilityRoutine(float duration)
        {
            isDashInvulnerable = true;
            yield return new WaitForSeconds(duration);
            isDashInvulnerable = false;
            dashInvulnCoroutine = null;
        }

        private void StopDashInvulnCoroutine()
        {
            if (dashInvulnCoroutine != null)
            {
                StopCoroutine(dashInvulnCoroutine);
                dashInvulnCoroutine = null;
            }
            isDashInvulnerable = false;
        }

        /// <summary>Applies damage to the player if alive, playing, and not currently invulnerable.</summary>
        public void TakeDamage(float damage)
        {
            if (damage <= 0f || IsDead || IsInvulnerable || health == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            health.TakeDamage(damage);
        }

        /// <summary>Increases max HP via upgrade and optionally heals by the added amount.</summary>
        public void IncreaseMaxHealth(float bonusAmount, bool healByAmount = true)
        {
            if (health == null || bonusAmount <= 0f) return;
            lastReportedHealth = -1f;
            health.IncreaseMaxHealth(bonusAmount, healByAmount);
        }

        /// <summary>Adds passive HP regeneration per second.</summary>
        public void AddHPRegen(float bonusPerSecond)
        {
            if (bonusPerSecond <= 0f) return;
            CurrentHPRegenPerSecond += bonusPerSecond;
        }

        /// <summary>Heals the player up to max HP.</summary>
        public void Heal(float amount)
        {
            if (health == null || amount <= 0f || IsDead) return;
            lastReportedHealth = -1f;
            health.Heal(amount);
        }

        private void HandleHealthChanged(float currentHp, float maxHp)
        {
            if (Mathf.Abs(currentHp - lastReportedHealth) < 0.25f && currentHp > 0f && currentHp < maxHp)
            {
                return;
            }

            lastReportedHealth = currentHp;
            GameEvents.RaiseHealthChanged(currentHp, maxHp);
        }

        private void HandleDamaged(float damage)
        {
            Color flashCol = playerConfig != null ? playerConfig.hurtFlashColor : new Color(1f, 0.3f, 0.3f, 1f);
            SpawnPlayerParticles(isDeath: false, flashCol);

            if (!IsDead && AudioManager.Instance != null) AudioManager.Instance.PlayPlayerHurt();
            if (balanceConfig != null)
            {
                GameEvents.RaiseCameraShakeRequested(balanceConfig.playerHurtShakeIntensity, balanceConfig.playerHurtShakeDuration);
            }

            GameEvents.RaisePlayerDamaged(damage);

            if (!IsDead)
            {
                StopHurtCoroutine();
                hurtCoroutine = StartCoroutine(HurtAndInvulnerabilityRoutine(flashCol));
            }
        }

        private void HandleDied()
        {
            StopHurtCoroutine();
            StopDashInvulnCoroutine();
            isHurtInvulnerable = false;
            isDashInvulnerable = false;

            if (playerCollider != null) playerCollider.enabled = false;
            if (playerController != null) playerController.StopMovementImmediate();
            if (weaponOrbitController != null) weaponOrbitController.SetWeaponsVisible(false);

            if (AudioManager.Instance != null) AudioManager.Instance.PlayPlayerDeath();
            if (deathVisual != null) deathVisual.PlayDeathAnimation();
            else if (spriteRenderer != null) spriteRenderer.color = baseColor;

            SpawnPlayerParticles(isDeath: true, new Color(1f, 0.45f, 0.22f, 1f));
            if (GameManager.Instance != null) GameManager.Instance.BeginPlayerDeathSequence();
        }

        private void SpawnPlayerParticles(bool isDeath, Color tint)
        {
            if (particleSpawner != null)
            {
                if (isDeath) particleSpawner.SpawnSecondaryParticles(transform.position, tint);
                else particleSpawner.SpawnParticles(transform.position, tint);
                return;
            }

            if (playerConfig == null) return;
            GameObject fallback = isDeath ? playerConfig.deathVfxPrefab : playerConfig.hurtVfxPrefab;
            VFXHelper.SpawnBurst(fallback, transform.position, tint);
        }

        private IEnumerator HurtAndInvulnerabilityRoutine(Color flashColor)
        {
            isHurtInvulnerable = true;
            float invulnDuration = playerConfig != null ? Mathf.Max(0.1f, playerConfig.invulnerabilityDuration) : 0.65f;
            float flashDuration = playerConfig != null ? Mathf.Clamp(playerConfig.hurtFlashDuration, 0.03f, invulnDuration) : 0.12f;

            if (spriteRenderer != null) spriteRenderer.color = flashColor;
            yield return new WaitForSeconds(flashDuration);

            float remaining = invulnDuration - flashDuration;
            bool dimmed = true;
            while (remaining > 0f && !IsDead)
            {
                if (spriteRenderer != null)
                {
                    Color c = baseColor;
                    c.a = dimmed ? 0.42f : 1f;
                    spriteRenderer.color = c;
                }
                dimmed = !dimmed;

                float step = Mathf.Min(0.07f, remaining);
                remaining -= step;
                yield return new WaitForSeconds(step);
            }

            if (spriteRenderer != null) spriteRenderer.color = baseColor;
            isHurtInvulnerable = false;
            hurtCoroutine = null;
        }

        private void StopHurtCoroutine()
        {
            if (hurtCoroutine != null)
            {
                StopCoroutine(hurtCoroutine);
                hurtCoroutine = null;
            }
        }
    }
}
