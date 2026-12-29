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
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(Health))]
    public abstract class EnemyBase : MonoBehaviour
    {
        public static readonly List<EnemyBase> ActiveEnemies = new List<EnemyBase>(64);

        private static readonly Color DefaultHitFlashColor = new Color(1f, 0.12f, 0.12f, 1f);

        [Header("Configuration")]
        [SerializeField] protected EnemyData enemyData;

        [Space]
        [Header("Components")]
        [SerializeField] protected Health health;
        [SerializeField] protected SpriteRenderer spriteRenderer;
        [SerializeField] protected Transform visualTransform;

        protected Rigidbody2D rb;
        protected Transform playerTarget;
        protected ArenaBounds arenaBounds;
        protected Pickup pickupPrefab;
        protected PickupData xpPickupData;

        protected float damageMultiplier = 1f;
        protected float variantSpeedMultiplier = 1f;
        protected EnemyVariantType variantType = EnemyVariantType.Normal;
        protected Color baseTintColor = Color.white;

        private Coroutine hitFlashCoroutine;
        private Action<EnemyBase> onDeathCallback;

        public bool IsAlive { get; private set; }
        public EnemyData Data => enemyData;
        public EnemyVariantType VariantType => variantType;
        public float ScaledContactDamage => (enemyData != null ? enemyData.contactDamage : 10f) * damageMultiplier;
        protected float EffectiveMoveSpeed => (enemyData != null ? enemyData.moveSpeed : 3f) * variantSpeedMultiplier;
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

            float baseScale = enemyData != null ? enemyData.visualScale : 1f;
            if (visualTransform != null)
            {
                visualTransform.localScale = Vector3.one * baseScale;
                visualTransform.localPosition = Vector3.zero;
            }

            if (enemyData != null && TryGetComponent(out CircleCollider2D circle))
            {
                circle.radius = enemyData.colliderRadius;
            }
        }

        protected virtual void OnEnemyInitialized() { }

        protected virtual void Update()
        {
            if (!IsAlive) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            UpdateBehavior(Time.deltaTime);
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

        public virtual void TakeDamage(float damage)
        {
            if (!IsAlive || damage <= 0f || health == null) return;
            health.TakeDamage(damage);
        }

        private void HandleHealthDamaged(float damage)
        {
            if (!IsAlive) return;

            if (gameObject.activeInHierarchy && spriteRenderer != null)
            {
                StopHitFlashCoroutine();
                hitFlashCoroutine = StartCoroutine(HitFlashRoutine());
            }
        }

        private void HandleHealthDied()
        {
            Die();
        }

        private IEnumerator HitFlashRoutine()
        {
            float duration = enemyData != null ? Mathf.Max(0.02f, enemyData.hitFlashDuration) : 0.1f;
            Color flashColor = enemyData != null ? enemyData.hitFlashColor : DefaultHitFlashColor;

            if (spriteRenderer != null) spriteRenderer.color = flashColor;
            yield return new WaitForSeconds(duration);

            hitFlashCoroutine = null;
            if (spriteRenderer != null) spriteRenderer.color = baseTintColor;
        }

        private void StopHitFlashCoroutine()
        {
            if (hitFlashCoroutine != null)
            {
                StopCoroutine(hitFlashCoroutine);
                hitFlashCoroutine = null;
                if (spriteRenderer != null) spriteRenderer.color = baseTintColor;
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

            if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyDeath();
            AlienSplatPool.TrySpawnSplat(transform.position);

            SpawnDeathDrop();

            if (GameManager.Instance != null) GameManager.Instance.RegisterEnemyDefeated();
            onDeathCallback?.Invoke(this);
            Destroy(gameObject);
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

        public virtual void DespawnCleanly()
        {
            if (!IsAlive) return;
            IsAlive = false;
            ActiveEnemies.Remove(this);
            StopHitFlashCoroutine();

            // Deactivate immediately so despawned enemies cannot deal contact damage on a same-frame Restart
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        public static void DespawnAllEnemies()
        {
            for (int i = ActiveEnemies.Count - 1; i >= 0; i--)
            {
                if (ActiveEnemies[i] != null) ActiveEnemies[i].DespawnCleanly();
            }
            ActiveEnemies.Clear();
        }
    }
}
