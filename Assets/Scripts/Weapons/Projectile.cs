using System.Collections.Generic;
using UnityEngine;
using ArenaSurvivor.Core;
using ArenaSurvivor.Enemies;
using ArenaSurvivor.Player;

namespace ArenaSurvivor.Weapons
{
    public enum ProjectileOwner
    {
        Player,
        Enemy
    }

    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class Projectile : MonoBehaviour
    {
        public static readonly List<Projectile> ActiveProjectiles = new List<Projectile>(64);

        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private GameObject hitVfxPrefab;

        private Rigidbody2D rb;
        private ProjectileOwner owner;
        private Vector2 direction;
        private float speed;
        private float damage;
        private float lifeTimer;
        private Color tintColor = Color.white;
        private float? hitSlowMultiplierOverride;
        private float? hitSlowDurationOverride;
        private bool hasHit;

        public ProjectileOwner Owner => owner;

        private void Awake()
        {
            CacheComponents();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnValidate()
        {
            CacheComponents();
        }

        private void CacheComponents()
        {
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void OnEnable()
        {
            if (!ActiveProjectiles.Contains(this)) ActiveProjectiles.Add(this);
        }

        private void OnDisable()
        {
            ActiveProjectiles.Remove(this);
        }

        public void Initialize(
            ProjectileOwner projectileOwner,
            Vector2 moveDirection,
            float moveSpeed,
            float hitDamage,
            float maxLifetime,
            Color color,
            float scale = 0.5f,
            float? hitSlowMult = null,
            float? hitSlowDur = null)
        {
            owner = projectileOwner;
            direction = moveDirection.sqrMagnitude > 0.0001f ? moveDirection.normalized : Vector2.right;
            speed = Mathf.Max(0.5f, moveSpeed);
            damage = Mathf.Max(0f, hitDamage);
            lifeTimer = Mathf.Max(0.05f, maxLifetime);
            tintColor = color;
            hitSlowMultiplierOverride = hitSlowMult;
            hitSlowDurationOverride = hitSlowDur;
            hasHit = false;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            transform.localScale = Vector3.one * Mathf.Max(0.08f, scale);

            if (spriteRenderer != null)
            {
                spriteRenderer.color = tintColor;
                spriteRenderer.sortingOrder = owner == ProjectileOwner.Player ? 18 : 19;
            }

            if (rb != null) rb.linearVelocity = direction * speed;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            lifeTimer -= Time.deltaTime;
            if (lifeTimer <= 0f) Destroy(gameObject);
        }

        private void FixedUpdate()
        {
            if (rb == null) return;

            bool isPlaying = GameManager.Instance == null || GameManager.Instance.IsPlaying;
            rb.linearVelocity = isPlaying ? direction * speed : Vector2.zero;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hasHit || other == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            if (other.GetComponent<ArenaWall>() != null)
            {
                ConsumeWithSpark();
                return;
            }

            if (owner == ProjectileOwner.Player)
            {
                if (other.TryGetComponent(out EnemyBase enemy) && enemy.IsAlive)
                {
                    hasHit = true;
                    enemy.TakeDamage(damage, hitSlowMultiplierOverride, hitSlowDurationOverride);
                    Destroy(gameObject);
                }
            }
            else if (other.CompareTag(Tags.Player) && other.TryGetComponent(out PlayerHealth playerHealth))
            {
                hasHit = true;
                playerHealth.TakeDamage(damage);
                ConsumeWithSpark();
            }
        }

        private void ConsumeWithSpark()
        {
            hasHit = true;
            VFXHelper.SpawnBurst(hitVfxPrefab, transform.position, tintColor);
            Destroy(gameObject);
        }

        public static void ClearEnemyProjectiles()
        {
            for (int i = ActiveProjectiles.Count - 1; i >= 0; i--)
            {
                Projectile p = ActiveProjectiles[i];
                if (p == null || p.Owner != ProjectileOwner.Enemy) continue;

                p.hasHit = true;
                p.gameObject.SetActive(false);
                Destroy(p.gameObject);
            }
        }

        public static void ClearAllProjectiles()
        {
            for (int i = ActiveProjectiles.Count - 1; i >= 0; i--)
            {
                Projectile p = ActiveProjectiles[i];
                if (p == null) continue;

                p.hasHit = true;
                p.gameObject.SetActive(false);
                Destroy(p.gameObject);
            }
            ActiveProjectiles.Clear();
        }
    }
}
