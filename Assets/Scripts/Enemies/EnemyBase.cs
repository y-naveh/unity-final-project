using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;
using ArenaSurvivor.Pickups;
using ArenaSurvivor.Player;

namespace ArenaSurvivor.Enemies
{
    /// <summary>
    /// Abstract base class shared by all enemy types (Dasher, Shooter, LaserSniper, EggBomber).
    /// Delegates hit points to the shared Health component and handles Hit-Slow, separation, contact damage,
    /// variant visuals, pooled slime splats, and pickup drops.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(Health))]
    public abstract class EnemyBase : MonoBehaviour
    {
        public static readonly List<EnemyBase> ActiveEnemies = new List<EnemyBase>(64);

        [Header("Configuration")]
        [SerializeField] protected EnemyData enemyData;

        [Space]
        [Header("Components")]
        [SerializeField] protected Health health;
        [SerializeField] protected SpriteRenderer spriteRenderer;
        [SerializeField] protected Transform visualTransform;
        [SerializeField] protected SpriteRenderer variantAuraRenderer;
        [SerializeField] protected ParticleSpawner particleSpawner;
        [Tooltip("Base local X/Y scale of the ground aura ring shown under hue variants.")]
        [SerializeField] private Vector2 variantAuraScale = new Vector2(1.35f, 1.05f);

        protected Rigidbody2D rb;
        protected Transform playerTarget;
        protected ArenaBounds arenaBounds;
        protected Pickup pickupPrefab;
        protected PickupData xpPickupData;

        protected float damageMultiplier = 1f;
        protected float variantSpeedMultiplier = 1f;
        protected EnemyVariantType variantType = EnemyVariantType.Normal;
        protected Vector3 baseVisualScale = Vector3.one;
        protected Color baseTintColor = Color.white;
        protected bool isTemporarilyImmuneToHitSlow;

        private float hitSlowTimer;
        private float activeHitSlowMultiplier = 1f;
        private float hitPunchTimer;
        private float hitPunchTotalDuration = 0.09f;
        private bool isColorOverridden;
        private Color overrideColor;
        private Coroutine hitFlashCoroutine;
        private Action<EnemyBase> onDeathCallback;

        public bool IsAlive { get; private set; }
        public EnemyData Data => enemyData;
        public EnemyVariantType VariantType => variantType;
        public bool IsImmuneToHitSlow => isTemporarilyImmuneToHitSlow || (enemyData != null && enemyData.immuneToHitSlow);
        public float ScaledContactDamage => (enemyData != null ? enemyData.contactDamage : 10f) * damageMultiplier;

        protected float EffectiveMoveSpeed
        {
            get
            {
                float baseSpeed = (enemyData != null ? enemyData.moveSpeed : 3f) * variantSpeedMultiplier;
                return hitSlowTimer > 0f && !IsImmuneToHitSlow ? baseSpeed * activeHitSlowMultiplier : baseSpeed;
            }
        }

        protected float ColliderRadius => enemyData != null ? enemyData.colliderRadius : 0.45f;

        protected virtual void Awake()
        {
            CacheComponents();
            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
            }

            if (TryGetComponent(out Collider2D col)) col.isTrigger = true;
        }

        protected virtual void OnValidate()
        {
            CacheComponents();
        }

        private void CacheComponents()
        {
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (health == null) health = GetComponent<Health>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (visualTransform == null) visualTransform = spriteRenderer != null ? spriteRenderer.transform : transform;
            if (particleSpawner == null) particleSpawner = GetComponent<ParticleSpawner>();
        }

        protected virtual void OnEnable()
        {
            if (!ActiveEnemies.Contains(this)) ActiveEnemies.Add(this);
            if (health == null) health = GetComponent<Health>();
            if (health != null)
            {
                health.OnDamaged += HandleHealthDamaged;
                health.OnDied += HandleHealthDied;
            }
        }

        protected virtual void OnDisable()
        {
            ActiveEnemies.Remove(this);
            StopHitFlashCoroutine();
            if (health != null)
            {
                health.OnDamaged -= HandleHealthDamaged;
                health.OnDied -= HandleHealthDied;
            }
        }

        /// <summary>Configures stats, wave scaling, hue variant modifiers, and shared Health for a newly spawned enemy.</summary>
        public virtual void Initialize(
            EnemyData data,
            Transform target,
            ArenaBounds bounds,
            float waveDamageMultiplier,
            Pickup dropPrefab,
            PickupData xpData,
            Action<EnemyBase> deathCallback = null,
            EnemyVariantModifiers? variant = null)
        {
            EnemyVariantModifiers mod = variant ?? EnemyVariantModifiers.Normal;
            enemyData = data != null ? data : enemyData;
            playerTarget = target;
            arenaBounds = bounds;
            pickupPrefab = dropPrefab;
            xpPickupData = xpData;
            onDeathCallback = deathCallback;

            variantType = mod.Type;
            damageMultiplier = Mathf.Max(0.1f, waveDamageMultiplier * Mathf.Max(0.1f, mod.DamageMultiplier));
            variantSpeedMultiplier = Mathf.Max(0.1f, mod.SpeedMultiplier);

            float rawHealth = enemyData != null ? Mathf.Max(1f, enemyData.maxHealth) : 50f;
            float scaledMaxHealth = Mathf.Max(1f, rawHealth * Mathf.Max(0.1f, mod.HealthMultiplier));
            if (health != null) health.Initialize(scaledMaxHealth);

            ResetCombatState();
            ApplyVisualSetup(mod);
            OnEnemyInitialized();
        }

        private void ResetCombatState()
        {
            IsAlive = true;
            isTemporarilyImmuneToHitSlow = false;
            hitSlowTimer = 0f;
            hitPunchTimer = 0f;
            isColorOverridden = false;
            StopHitFlashCoroutine();
        }

        private void ApplyVisualSetup(EnemyVariantModifiers mod)
        {
            Color primary = enemyData != null ? enemyData.primaryColor : Color.white;
            baseTintColor = primary * mod.SpriteTint;

            if (spriteRenderer != null)
            {
                if (enemyData != null && enemyData.enemySprite != null) spriteRenderer.sprite = enemyData.enemySprite;
                spriteRenderer.flipX = false;
                spriteRenderer.sortingOrder = 10;
                spriteRenderer.color = baseTintColor;
            }

            float scaleMult = Mathf.Max(0.5f, mod.ScaleMultiplier);
            float baseScale = enemyData != null ? enemyData.visualScale : 1f;
            if (visualTransform != null)
            {
                baseVisualScale = Vector3.one * (baseScale * scaleMult);
                visualTransform.localScale = baseVisualScale;
                visualTransform.localPosition = Vector3.zero;
            }

            if (enemyData != null && TryGetComponent(out CircleCollider2D circle))
            {
                circle.radius = enemyData.colliderRadius * scaleMult;
            }

            ConfigureVariantAura(mod, scaleMult);
        }

        private void ConfigureVariantAura(EnemyVariantModifiers mod, float scaleMult)
        {
            if (variantAuraRenderer == null) return;

            bool showAura = mod.Type != EnemyVariantType.Normal;
            variantAuraRenderer.gameObject.SetActive(showAura);
            if (!showAura) return;

            variantAuraRenderer.color = mod.AuraColor;
            variantAuraRenderer.sortingOrder = 9;
            variantAuraRenderer.transform.localScale = new Vector3(variantAuraScale.x * scaleMult, variantAuraScale.y * scaleMult, 1f);
        }

        protected virtual void OnEnemyInitialized() { }

        protected virtual void Update()
        {
            if (!IsAlive) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            float dt = Time.deltaTime;
            TickHitFeedback(dt);
            UpdateBehavior(dt);
        }

        protected virtual void FixedUpdate()
        {
            if (!IsAlive) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            FixedUpdateBehavior(Time.fixedDeltaTime);
            ClampInsideArena();
        }

        protected abstract void UpdateBehavior(float dt);
        protected virtual void FixedUpdateBehavior(float fdt) { }

        protected void MoveWithVelocity(Vector2 velocity, float fdt, bool applySeparation = true)
        {
            if (rb == null) return;
            Vector2 finalVel = applySeparation ? velocity + ComputeSoftSeparationVector() : velocity;
            Vector2 nextPos = rb.position + finalVel * fdt;
            if (arenaBounds != null) nextPos = arenaBounds.ClampPosition(nextPos, ColliderRadius);
            rb.MovePosition(nextPos);
        }

        protected void ClampInsideArena()
        {
            if (arenaBounds == null || rb == null) return;
            Vector2 clamped = arenaBounds.ClampPosition(rb.position, ColliderRadius);
            if ((clamped - rb.position).sqrMagnitude > 0.0001f) rb.MovePosition(clamped);
        }

        protected Vector2 DirectionToPlayer()
        {
            if (playerTarget == null || rb == null) return Vector2.zero;
            Vector2 diff = (Vector2)playerTarget.position - rb.position;
            return diff.sqrMagnitude > 0.0001f ? diff.normalized : Vector2.right;
        }

        protected float DistanceToPlayer()
        {
            return playerTarget != null && rb != null ? Vector2.Distance(rb.position, playerTarget.position) : float.MaxValue;
        }

        protected void UpdateFacingDirection(float horizontalDirX)
        {
            if (spriteRenderer != null && Mathf.Abs(horizontalDirX) > 0.05f)
            {
                spriteRenderer.flipX = horizontalDirX < 0f;
            }
        }

        protected void SetTelegraphColorOverride(bool active, Color color)
        {
            isColorOverridden = active;
            overrideColor = color;
            if (hitFlashCoroutine == null) RestoreActiveSpriteColor();
        }

        protected void RestoreActiveSpriteColor()
        {
            if (spriteRenderer == null) return;
            spriteRenderer.color = isColorOverridden ? overrideColor : baseTintColor;
        }

        private Vector2 ComputeSoftSeparationVector()
        {
            float sepRadius = enemyData != null ? enemyData.separationRadius : 0.95f;
            float sepForce = enemyData != null ? enemyData.separationForce : 3.2f;
            if (sepRadius <= 0.01f || sepForce <= 0.01f || rb == null) return Vector2.zero;

            float radiusSq = sepRadius * sepRadius;
            Vector2 push = Vector2.zero;
            Vector2 myPos = rb.position;

            for (int i = 0; i < ActiveEnemies.Count; i++)
            {
                EnemyBase other = ActiveEnemies[i];
                if (other == null || other == this || !other.IsAlive) continue;

                Vector2 diff = myPos - (Vector2)other.transform.position;
                float distSq = diff.sqrMagnitude;
                if (distSq > 0.0001f && distSq < radiusSq)
                {
                    float dist = Mathf.Sqrt(distSq);
                    push += (diff / dist) * (1f - dist / sepRadius);
                }
            }

            return Vector2.ClampMagnitude(push * sepForce, sepForce);
        }

        /// <summary>Applies damage via the shared Health component and triggers Hit-Slow micro-stagger.</summary>
        public virtual void TakeDamage(float damage, float? hitSlowMultOverride = null, float? hitSlowDurOverride = null)
        {
            if (!IsAlive || damage <= 0f || health == null) return;

            ApplyHitSlow(hitSlowMultOverride, hitSlowDurOverride);
            health.TakeDamage(damage);
        }

        protected virtual void ApplyHitSlow(float? multiplierOverride = null, float? durationOverride = null)
        {
            if (IsImmuneToHitSlow) return;

            float mult = multiplierOverride ?? (enemyData != null ? enemyData.hitSlowMultiplier : 0.15f);
            float dur = durationOverride ?? (enemyData != null ? enemyData.hitSlowDuration : 0.1f);
            activeHitSlowMultiplier = Mathf.Clamp01(mult);
            hitSlowTimer = Mathf.Max(hitSlowTimer, dur);
        }

        private void HandleHealthDamaged(float damage)
        {
            if (!IsAlive) return;

            hitPunchTotalDuration = enemyData != null ? Mathf.Max(0.02f, enemyData.hitPunchDuration) : 0.09f;
            hitPunchTimer = hitPunchTotalDuration;

            if (gameObject.activeInHierarchy && spriteRenderer != null)
            {
                StopHitFlashCoroutine();
                hitFlashCoroutine = StartCoroutine(HitFlashRoutine());
            }

            Color sparkColor = enemyData != null ? enemyData.secondaryColor : Color.white;
            SpawnEnemyParticles(isDeath: false, sparkColor);
        }

        private void HandleHealthDied()
        {
            Die();
        }

        private IEnumerator HitFlashRoutine()
        {
            float duration = enemyData != null ? Mathf.Max(0.03f, enemyData.hitFlashDuration) : 0.08f;
            Color flashColor = variantType == EnemyVariantType.Normal
                ? (enemyData != null ? enemyData.hitFlashColor : new Color(1f, 0.55f, 0.55f, 0.52f))
                : (enemyData != null ? enemyData.variantHitFlashColor : new Color(1f, 1f, 1f, 0.55f));

            if (spriteRenderer != null) spriteRenderer.color = flashColor;
            yield return new WaitForSeconds(duration);

            hitFlashCoroutine = null;
            RestoreActiveSpriteColor();
        }

        private void StopHitFlashCoroutine()
        {
            if (hitFlashCoroutine != null)
            {
                StopCoroutine(hitFlashCoroutine);
                hitFlashCoroutine = null;
            }
        }

        private void TickHitFeedback(float dt)
        {
            if (hitSlowTimer > 0f) hitSlowTimer -= dt;
            if (hitPunchTimer <= 0f || visualTransform == null) return;

            hitPunchTimer -= dt;
            float t = Mathf.Clamp01(hitPunchTimer / hitPunchTotalDuration);
            float punchScale = enemyData != null ? enemyData.hitPunchScale : 1.22f;
            visualTransform.localScale = baseVisualScale * Mathf.Lerp(1f, punchScale, t);

            float shakeMag = (enemyData != null ? enemyData.hitShakeOffset : 0.07f) * t;
            Vector2 jitter = UnityEngine.Random.insideUnitCircle * shakeMag;
            visualTransform.localPosition = new Vector3(jitter.x, jitter.y, 0f);

            if (hitPunchTimer <= 0f)
            {
                visualTransform.localScale = baseVisualScale;
                visualTransform.localPosition = Vector3.zero;
            }
        }

        protected virtual void OnTriggerEnter2D(Collider2D other) => TryDealContactDamage(other);
        protected virtual void OnTriggerStay2D(Collider2D other) => TryDealContactDamage(other);
        protected virtual void OnCollisionEnter2D(Collision2D collision) => TryDealContactDamage(collision != null ? collision.collider : null);
        protected virtual void OnCollisionStay2D(Collision2D collision) => TryDealContactDamage(collision != null ? collision.collider : null);

        private void TryDealContactDamage(Collider2D other)
        {
            if (!IsAlive || other == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            if (!other.CompareTag(Tags.Player)) return;

            if (other.TryGetComponent(out PlayerHealth playerHealth))
            {
                playerHealth.TakeDamage(ScaledContactDamage);
            }
        }

        protected virtual void Die()
        {
            if (!IsAlive) return;
            IsAlive = false;
            ActiveEnemies.Remove(this);
            StopHitFlashCoroutine();

            Color popColor = enemyData != null ? enemyData.secondaryColor : new Color(0.35f, 1f, 0.45f, 1f);
            SpawnEnemyParticles(isDeath: true, popColor);

            if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyDeath();
            AlienSplatPool.TrySpawnSplat(transform.position);

            SpawnDeathDrop();

            if (GameManager.Instance != null) GameManager.Instance.RegisterEnemyDefeated();
            onDeathCallback?.Invoke(this);
            Destroy(gameObject);
        }

        private void SpawnEnemyParticles(bool isDeath, Color tint)
        {
            if (particleSpawner != null)
            {
                if (isDeath) particleSpawner.SpawnSecondaryParticles(transform.position, tint);
                else particleSpawner.SpawnParticles(transform.position, tint);
                return;
            }

            if (enemyData == null) return;
            GameObject fallback = isDeath ? enemyData.deathVfxPrefab : enemyData.hitVfxPrefab;
            VFXHelper.SpawnBurst(fallback, transform.position, tint);
        }

        // Mutually exclusive roll: each kill drops EITHER a Red Health crystal (X%) OR Blue XP crystal(s)
        private void SpawnDeathDrop()
        {
            GameBalanceConfig balance = GameManager.Instance != null ? GameManager.Instance.BalanceConfig : null;
            float healthDropChance = balance != null ? Mathf.Clamp01(balance.healthCrystalDropChance) : 0f;

            if (healthDropChance > 0f && UnityEngine.Random.value < healthDropChance && TrySpawnHealthCrystal(balance))
            {
                return;
            }

            SpawnXPDrops(balance);
        }

        private void SpawnXPDrops(GameBalanceConfig balance)
        {
            if (pickupPrefab == null || xpPickupData == null) return;

            float scatterRadius = balance != null ? balance.xpDropScatterRadius : 0.45f;
            float totalXp = enemyData != null ? enemyData.xpValue : xpPickupData.defaultAmount;
            int orbCount = enemyData != null ? Mathf.Max(1, enemyData.xpOrbCount) : 1;
            int xpPerOrb = Mathf.Max(1, Mathf.RoundToInt(totalXp / orbCount));

            for (int i = 0; i < orbCount; i++)
            {
                Vector2 offset = orbCount > 1 ? UnityEngine.Random.insideUnitCircle * scatterRadius : Vector2.zero;
                Vector3 spawnPos = ClampDropPosition(transform.position + (Vector3)offset);
                Pickup pickup = Instantiate(pickupPrefab, spawnPos, Quaternion.identity);
                pickup.Initialize(xpPickupData, xpPerOrb, playerTarget);
            }
        }

        private bool TrySpawnHealthCrystal(GameBalanceConfig balance)
        {
            if (balance == null || balance.healthPickupData == null) return false;

            Pickup prefab = pickupPrefab != null ? pickupPrefab : balance.pickupPrefab;
            if (prefab == null) return false;

            Vector3 spawnPos = ClampDropPosition(
                transform.position + (Vector3)(UnityEngine.Random.insideUnitCircle * balance.healthCrystalScatterRadius)
            );
            int healAmount = Mathf.Max(1, Mathf.RoundToInt(balance.healthCrystalHealAmount));
            Pickup pickup = Instantiate(prefab, spawnPos, Quaternion.identity);
            pickup.Initialize(balance.healthPickupData, healAmount, playerTarget);
            return true;
        }

        private Vector3 ClampDropPosition(Vector3 pos)
        {
            if (arenaBounds == null) return pos;
            GameBalanceConfig balance = GameManager.Instance != null ? GameManager.Instance.BalanceConfig : null;
            float padding = balance != null ? balance.pickupDropWallPadding : 0.4f;
            Vector2 clamped = arenaBounds.ClampPosition(pos, padding);
            return new Vector3(clamped.x, clamped.y, 0f);
        }

        /// <summary>Removes the enemy cleanly at wave end without awarding kill count or XP drops.</summary>
        public virtual void DespawnCleanly(bool playVfx = true)
        {
            if (!IsAlive) return;
            IsAlive = false;
            ActiveEnemies.Remove(this);
            StopHitFlashCoroutine();

            if (playVfx)
            {
                Color tint = enemyData != null ? enemyData.secondaryColor : Color.white;
                SpawnEnemyParticles(isDeath: false, tint);
            }

            Destroy(gameObject);
        }

        /// <summary>Despawns all currently active enemies in the arena.</summary>
        public static void DespawnAllEnemies(bool playVfx)
        {
            for (int i = ActiveEnemies.Count - 1; i >= 0; i--)
            {
                if (ActiveEnemies[i] != null) ActiveEnemies[i].DespawnCleanly(playVfx);
            }
            ActiveEnemies.Clear();
        }
    }
}
