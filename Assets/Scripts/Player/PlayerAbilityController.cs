using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ArenaSurvivor.Audio;
using ArenaSurvivor.Core;
using ArenaSurvivor.Enemies;
using ArenaSurvivor.Weapons;

namespace ArenaSurvivor.Player
{
    public class PlayerAbilityController : MonoBehaviour
    {
        [Header("Configuration & References")]
        [SerializeField] private SpecialAbilityConfig abilityConfig;
        [SerializeField] private ArenaBounds arenaBounds;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerHealth playerHealth;

        [Header("Allied Laser Beam Visuals")]
        [SerializeField] private LineRenderer laserBeamLine;
        [SerializeField] private LineRenderer laserCoreLine;

        private readonly RaycastHit2D[] laserHitBuffer = new RaycastHit2D[32];
        private readonly HashSet<EnemyBase> laserDamagedEnemies = new HashSet<EnemyBase>();

        private ContactFilter2D laserContactFilter;
        private Coroutine laserVisualCoroutine;
        private float cooldownRemaining;
        private float cooldownDuration;

        public SpecialAbilityType UnlockedAbility { get; private set; } = SpecialAbilityType.None;
        public SpecialAbilityConfig Config => abilityConfig;
        public float CooldownRemaining => cooldownRemaining;
        public float CooldownDuration => cooldownDuration;
        public bool IsReady => UnlockedAbility != SpecialAbilityType.None && cooldownRemaining <= 0f;

        private void Awake()
        {
            CacheComponents();
            ConfigureLine(laserBeamLine, 14);
            ConfigureLine(laserCoreLine, 15);
            ConfigureLaserFilter();
        }

        private void OnValidate()
        {
            CacheComponents();
            ConfigureLaserFilter();
        }

        private void OnDisable()
        {
            HideLaserVisuals();
        }

        private void CacheComponents()
        {
            if (playerController == null) playerController = GetComponent<PlayerController>();
            if (playerHealth == null) playerHealth = GetComponent<PlayerHealth>();
        }

        private void ConfigureLaserFilter()
        {
            laserContactFilter = new ContactFilter2D();
            LayerMask mask = abilityConfig != null ? abilityConfig.laserBeamTargetLayers : (LayerMask)~0;
            laserContactFilter.SetLayerMask(mask);
            laserContactFilter.useLayerMask = true;
            laserContactFilter.useTriggers = true;
        }

        private static void ConfigureLine(LineRenderer lr, int sortingOrder)
        {
            if (lr == null) return;
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.sortingOrder = sortingOrder;
            lr.enabled = false;
        }

        public void UnlockAbility(SpecialAbilityType ability)
        {
            UnlockedAbility = ability;
            cooldownDuration = abilityConfig != null ? abilityConfig.GetCooldown(ability) : 4f;
            cooldownRemaining = 0f;

            Sprite icon = abilityConfig != null ? abilityConfig.GetIcon(ability) : null;
            GameEvents.RaiseSpecialAbilityChanged(UnlockedAbility, icon);
            GameEvents.RaiseSpecialAbilityCooldownUpdated(0f, cooldownDuration);
        }

        public void ResetAbility()
        {
            HideLaserVisuals();
            UnlockedAbility = SpecialAbilityType.None;
            cooldownRemaining = 0f;
            cooldownDuration = 0f;

            GameEvents.RaiseSpecialAbilityChanged(SpecialAbilityType.None, null);
            GameEvents.RaiseSpecialAbilityCooldownUpdated(0f, 0f);
        }

        private void Update()
        {
            if (UnlockedAbility == SpecialAbilityType.None) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            if (playerHealth != null && playerHealth.IsDead) return;

            TickCooldown(Time.deltaTime);

            // Auto-cast passively as soon as cooldown finishes and at least one live enemy is in the arena
            if (IsReady)
            {
                EnemyBase nearest = FindNearestAliveEnemy();
                if (nearest != null) ActivateUnlockedAbility(nearest);
            }
        }

        private void TickCooldown(float dt)
        {
            if (cooldownRemaining <= 0f) return;

            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - dt);
            GameEvents.RaiseSpecialAbilityCooldownUpdated(cooldownRemaining, cooldownDuration);
        }

        private void ActivateUnlockedAbility(EnemyBase nearestEnemy)
        {
            if (abilityConfig == null) return;

            if (UnlockedAbility == SpecialAbilityType.EggBomb) ExecuteEggBomb();
            else if (UnlockedAbility == SpecialAbilityType.LaserBeam) ExecuteLaserBeam(nearestEnemy);
            else if (UnlockedAbility == SpecialAbilityType.ShooterOrb) ExecuteShooterOrb(nearestEnemy);

            cooldownDuration = abilityConfig.GetCooldown(UnlockedAbility);
            cooldownRemaining = cooldownDuration;
            GameEvents.RaiseSpecialAbilityCooldownUpdated(cooldownRemaining, cooldownDuration);
        }

        private void ExecuteEggBomb()
        {
            if (abilityConfig.eggBombPrefab == null) return;

            PlayerEggBomb bomb = Instantiate(abilityConfig.eggBombPrefab, transform.position, Quaternion.identity);
            bomb.Initialize(
                abilityConfig.eggBombFuseDuration,
                abilityConfig.eggBombRadius,
                abilityConfig.eggBombDamage,
                abilityConfig.eggBombAoeColor,
                abilityConfig.eggBombSpriteTint
            );

            if (AudioManager.Instance != null) AudioManager.Instance.PlayAbilityEggDrop();
        }

        private void ExecuteLaserBeam(EnemyBase targetEnemy)
        {
            Vector2 dir = DirectionToward(targetEnemy);
            Vector2 origin = (Vector2)transform.position + dir * abilityConfig.laserBeamOriginOffset;
            Vector2 endPoint = ComputeClippedBeamEnd(origin, dir, abilityConfig.laserBeamMaxLength);

            ApplyPiercingLaserDamage(origin, endPoint);

            HideLaserVisuals();
            laserVisualCoroutine = StartCoroutine(LaserBeamVisualRoutine(origin, endPoint));
            if (AudioManager.Instance != null) AudioManager.Instance.PlayAbilityLaser();
        }

        private void ExecuteShooterOrb(EnemyBase targetEnemy)
        {
            if (abilityConfig.shooterOrbPrefab == null) return;

            Vector2 dir = DirectionToward(targetEnemy);
            Vector3 spawnPos = transform.position + (Vector3)(dir * abilityConfig.shooterOrbOriginOffset);
            Projectile orb = Instantiate(abilityConfig.shooterOrbPrefab, spawnPos, Quaternion.identity);
            orb.Initialize(
                ProjectileOwner.Player,
                dir,
                abilityConfig.shooterOrbSpeed,
                abilityConfig.shooterOrbDamage,
                abilityConfig.shooterOrbLifetime,
                abilityConfig.shooterOrbColor,
                abilityConfig.shooterOrbScale
            );

            if (AudioManager.Instance != null) AudioManager.Instance.PlayAbilityShooterOrb();
        }

        private Vector2 DirectionToward(EnemyBase target)
        {
            if (target != null)
            {
                Vector2 toTarget = (Vector2)target.transform.position - (Vector2)transform.position;
                if (toTarget.sqrMagnitude > 0.0001f) return toTarget.normalized;
            }
            return playerController != null ? playerController.FacingDirection : Vector2.right;
        }

        private EnemyBase FindNearestAliveEnemy()
        {
            EnemyBase best = null;
            float bestDistSq = float.MaxValue;
            Vector2 myPos = transform.position;

            for (int i = 0; i < EnemyBase.ActiveEnemies.Count; i++)
            {
                EnemyBase enemy = EnemyBase.ActiveEnemies[i];
                if (enemy == null || !enemy.IsAlive) continue;

                float distSq = ((Vector2)enemy.transform.position - myPos).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = enemy;
                }
            }
            return best;
        }

        private void ApplyPiercingLaserDamage(Vector2 origin, Vector2 endPoint)
        {
            Vector2 delta = endPoint - origin;
            float length = delta.magnitude;
            if (length < 0.05f) return;

            ConfigureLaserFilter();
            float radius = Mathf.Max(0.08f, abilityConfig.laserBeamWidth * 0.5f);
            int hitCount = Physics2D.CircleCast(origin, radius, delta / length, laserContactFilter, laserHitBuffer, length);

            laserDamagedEnemies.Clear();
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D col = laserHitBuffer[i].collider;
                if (col == null) continue;

                EnemyBase enemy = col.GetComponentInParent<EnemyBase>();
                if (enemy == null || !enemy.IsAlive || !laserDamagedEnemies.Add(enemy)) continue;

                enemy.TakeDamage(abilityConfig.laserBeamDamage);
            }
        }

        private IEnumerator LaserBeamVisualRoutine(Vector2 origin, Vector2 endPoint)
        {
            float duration = abilityConfig.laserBeamActiveDuration;
            float outerW = abilityConfig.laserBeamWidth;
            float coreW = outerW * abilityConfig.laserBeamCoreWidthFraction;
            Color outerCol = abilityConfig.laserBeamOuterColor;
            Color coreCol = abilityConfig.laserBeamCoreColor;

            SetLineGeometry(laserBeamLine, origin, endPoint, outerW, outerCol);
            SetLineGeometry(laserCoreLine, origin, endPoint, coreW, coreCol);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (GameManager.Instance == null || GameManager.Instance.IsPlaying)
                {
                    elapsed += Time.deltaTime;
                    float fade = 1f - Mathf.Clamp01(elapsed / duration);
                    UpdateLineFade(laserBeamLine, outerW * Mathf.Lerp(0.65f, 1f, fade), outerCol, fade);
                    UpdateLineFade(laserCoreLine, coreW * Mathf.Lerp(0.55f, 1f, fade), coreCol, fade);
                }
                yield return null;
            }

            laserVisualCoroutine = null;
            HideLaserVisuals();
        }

        private static void SetLineGeometry(LineRenderer lr, Vector2 start, Vector2 end, float width, Color color)
        {
            if (lr == null) return;
            lr.enabled = true;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.startColor = color;
            lr.endColor = color;
            lr.SetPosition(0, new Vector3(start.x, start.y, 0f));
            lr.SetPosition(1, new Vector3(end.x, end.y, 0f));
        }

        private static void UpdateLineFade(LineRenderer lr, float width, Color baseColor, float fade)
        {
            if (lr == null) return;
            lr.startWidth = width;
            lr.endWidth = width;
            Color c = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * fade);
            lr.startColor = c;
            lr.endColor = c;
        }

        private void HideLaserVisuals()
        {
            if (laserVisualCoroutine != null)
            {
                StopCoroutine(laserVisualCoroutine);
                laserVisualCoroutine = null;
            }
            if (laserBeamLine != null) laserBeamLine.enabled = false;
            if (laserCoreLine != null) laserCoreLine.enabled = false;
        }

        // Ray-box slab clip against ArenaBounds so the beam stops cleanly on the spaceship deck walls
        private Vector2 ComputeClippedBeamEnd(Vector2 origin, Vector2 dir, float maxLength)
        {
            if (arenaBounds == null || dir.sqrMagnitude < 0.0001f)
            {
                return origin + dir.normalized * maxLength;
            }

            Vector2 normDir = dir.normalized;
            Vector2 center = arenaBounds.Center;
            float minX = center.x - arenaBounds.HalfWidth;
            float maxX = center.x + arenaBounds.HalfWidth;
            float minY = center.y - arenaBounds.HalfHeight;
            float maxY = center.y + arenaBounds.HalfHeight;
            float bestT = maxLength;

            if (Mathf.Abs(normDir.x) > 0.0001f)
            {
                float tx1 = (minX - origin.x) / normDir.x;
                float tx2 = (maxX - origin.x) / normDir.x;
                if (tx1 > 0f) bestT = Mathf.Min(bestT, tx1);
                if (tx2 > 0f) bestT = Mathf.Min(bestT, tx2);
            }

            if (Mathf.Abs(normDir.y) > 0.0001f)
            {
                float ty1 = (minY - origin.y) / normDir.y;
                float ty2 = (maxY - origin.y) / normDir.y;
                if (ty1 > 0f) bestT = Mathf.Min(bestT, ty1);
                if (ty2 > 0f) bestT = Mathf.Min(bestT, ty2);
            }

            return origin + normDir * Mathf.Max(0.2f, bestT);
        }
    }
}
