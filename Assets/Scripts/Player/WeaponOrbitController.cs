using System;
using System.Collections.Generic;
using UnityEngine;
using ArenaSurvivor.Core;
using ArenaSurvivor.Enemies;
using ArenaSurvivor.Upgrades;
using ArenaSurvivor.Weapons;

namespace ArenaSurvivor.Player
{
    public class WeaponOrbitController : MonoBehaviour
    {
        private static readonly Vector2[] DefaultXOffsets =
        {
            new Vector2(0.85f, 0.75f),
            new Vector2(-0.85f, 0.75f),
            new Vector2(0.85f, -0.75f),
            new Vector2(-0.85f, -0.75f)
        };

        [Header("Configuration")]
        [SerializeField] private PlayerConfig playerConfig;
        [SerializeField] private UpgradeConfig upgradeConfig;
        [SerializeField] private WeaponData weaponDataOverride;
        [SerializeField] private WeaponController weaponPrefabOverride;
        [SerializeField] private Transform weaponsParent;

        private readonly List<WeaponController> activeWeapons = new List<WeaponController>();
        private readonly List<EnemyBase> enemiesInRange = new List<EnemyBase>(32);

        private Vector2 cachedPlayerPos;
        private Comparison<EnemyBase> distanceComparison;

        public float DamageBonusFlat { get; private set; }
        public float DamageMultiplier { get; private set; } = 1f;
        public float FireRateMultiplier { get; private set; } = 1f;
        public int FireRatePicksInCurrentTier { get; private set; }

        public WeaponData ActiveWeaponData =>
            weaponDataOverride != null
                ? weaponDataOverride
                : (playerConfig != null ? playerConfig.startingWeaponData : null);

        public float ActiveWeaponRange => ActiveWeaponData != null ? ActiveWeaponData.range : 4.4f;
        public int CurrentWeaponCount => activeWeapons.Count;
        public int MaxWeapons => upgradeConfig != null ? Mathf.Max(1, upgradeConfig.maxWeapons) : 4;
        public int FireRateUpgradesPerWeapon => upgradeConfig != null ? Mathf.Max(1, upgradeConfig.fireRateUpgradesPerWeapon) : 3;
        public bool CanAddWeapon => CurrentWeaponCount < MaxWeapons;
        public bool IsNextFireRatePickWeaponUnlock => CanAddWeapon && FireRatePicksInCurrentTier + 1 >= FireRateUpgradesPerWeapon;

        public float EffectiveDamagePerShot
        {
            get
            {
                float baseDmg = ActiveWeaponData != null ? ActiveWeaponData.baseDamage : 34f;
                return Mathf.Max(1f, (baseDmg + DamageBonusFlat) * DamageMultiplier);
            }
        }

        public float EffectiveFireRate
        {
            get
            {
                float baseRate = ActiveWeaponData != null ? ActiveWeaponData.fireRate : 1.45f;
                return Mathf.Max(0.1f, baseRate * FireRateMultiplier);
            }
        }

        private void Awake()
        {
            distanceComparison = CompareEnemiesByDistanceToPlayer;
            if (weaponsParent == null) weaponsParent = transform;
        }

        public void ResetWeapons()
        {
            for (int i = 0; i < activeWeapons.Count; i++)
            {
                if (activeWeapons[i] != null) Destroy(activeWeapons[i].gameObject);
            }
            activeWeapons.Clear();

            DamageBonusFlat = 0f;
            DamageMultiplier = 1f;
            FireRateMultiplier = 1f;
            FireRatePicksInCurrentTier = 0;

            int startingCount = playerConfig != null ? Mathf.Clamp(playerConfig.startingWeaponCount, 1, MaxWeapons) : 1;
            for (int i = 0; i < startingCount; i++)
            {
                AddWeaponInternal(raiseEvent: false);
            }

            ApplyFixedSlotPositions();
            SetWeaponsVisible(true);
            GameEvents.RaiseWeaponCountChanged(CurrentWeaponCount, MaxWeapons);
        }

        public void SetWeaponsVisible(bool visible)
        {
            if (weaponsParent != null && weaponsParent != transform)
            {
                weaponsParent.gameObject.SetActive(visible);
                return;
            }

            for (int i = 0; i < activeWeapons.Count; i++)
            {
                if (activeWeapons[i] != null) activeWeapons[i].gameObject.SetActive(visible);
            }
        }

        public bool AddWeapon()
        {
            if (!CanAddWeapon) return false;
            AddWeaponInternal(raiseEvent: true);
            ApplyFixedSlotPositions();
            return true;
        }

        public void ApplyDamageUpgrade(float flatBonus, float percentBonus)
        {
            DamageBonusFlat += Mathf.Max(0f, flatBonus);
            DamageMultiplier += Mathf.Max(0f, percentBonus) * 0.01f;
        }

        // Every X Fire Rate picks mounts +1 weapon and resets bonus fire rate to 1.0x until maxWeapons is reached
        public bool ApplyTieredFireRateUpgrade(float fireRateBonusFraction)
        {
            float bonus = Mathf.Max(0f, fireRateBonusFraction);
            if (!CanAddWeapon)
            {
                FireRateMultiplier += bonus;
                return false;
            }

            FireRatePicksInCurrentTier++;
            if (FireRatePicksInCurrentTier >= FireRateUpgradesPerWeapon)
            {
                FireRatePicksInCurrentTier = 0;
                FireRateMultiplier = 1f;
                AddWeapon();
                return true;
            }

            FireRateMultiplier += bonus;
            return false;
        }

        private void AddWeaponInternal(bool raiseEvent)
        {
            WeaponData data = ActiveWeaponData;
            WeaponController prefab = weaponPrefabOverride != null
                ? weaponPrefabOverride
                : (data != null ? data.weaponPrefab : null);

            if (prefab == null)
            {
                Debug.LogWarning("[WeaponOrbitController] Missing weapon prefab reference.", this);
                return;
            }

            WeaponController instance = Instantiate(prefab, weaponsParent);
            instance.name = $"Weapon_{activeWeapons.Count + 1}";
            instance.Initialize(data);
            activeWeapons.Add(instance);

            if (raiseEvent) GameEvents.RaiseWeaponCountChanged(CurrentWeaponCount, MaxWeapons);
        }

        private void Update()
        {
            if (activeWeapons.Count == 0) return;

            ApplyFixedSlotPositions();
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            AcquireTargetsInRange();
            TickAllWeapons(Time.deltaTime);
        }

        private void TickAllWeapons(float dt)
        {
            float damage = EffectiveDamagePerShot;
            float fireRate = EffectiveFireRate;

            // Modulo assignment spreads fire across up to N distinct nearest targets
            for (int i = 0; i < activeWeapons.Count; i++)
            {
                WeaponController weapon = activeWeapons[i];
                if (weapon == null) continue;

                Vector2 slotOffset = GetSlotOffset(i);
                float idleAngle = slotOffset.x >= 0f ? 0f : 180f;
                EnemyBase target = enemiesInRange.Count > 0 ? enemiesInRange[i % enemiesInRange.Count] : null;
                weapon.TickWeapon(dt, target, idleAngle, damage, fireRate);
            }
        }

        private void ApplyFixedSlotPositions()
        {
            for (int i = 0; i < activeWeapons.Count; i++)
            {
                WeaponController weapon = activeWeapons[i];
                if (weapon == null) continue;

                Vector2 offset = GetSlotOffset(i);
                weapon.SetOrbitAnchor(new Vector3(offset.x, offset.y, 0f));
            }
        }

        private Vector2 GetSlotOffset(int index)
        {
            Vector2[] offsets = playerConfig != null && playerConfig.weaponSlotOffsets != null && playerConfig.weaponSlotOffsets.Length > 0
                ? playerConfig.weaponSlotOffsets
                : DefaultXOffsets;

            if (index < offsets.Length) return offsets[index];

            // Fallback radial ring if maxWeapons is tuned above the configured X-formation slots
            int extraCount = Mathf.Max(1, MaxWeapons - offsets.Length);
            int extraIdx = index - offsets.Length;
            float rad = (extraIdx / (float)extraCount) * Mathf.PI * 2f;
            return new Vector2(Mathf.Cos(rad) * 1.15f, Mathf.Sin(rad) * 1.15f);
        }

        private void AcquireTargetsInRange()
        {
            enemiesInRange.Clear();
            cachedPlayerPos = transform.position;
            float rangeSq = ActiveWeaponRange * ActiveWeaponRange;

            var allEnemies = EnemyBase.ActiveEnemies;
            for (int i = 0; i < allEnemies.Count; i++)
            {
                EnemyBase enemy = allEnemies[i];
                if (enemy == null || !enemy.IsAlive) continue;

                if (((Vector2)enemy.transform.position - cachedPlayerPos).sqrMagnitude <= rangeSq)
                {
                    enemiesInRange.Add(enemy);
                }
            }

            if (enemiesInRange.Count > 1) enemiesInRange.Sort(distanceComparison);
        }

        private int CompareEnemiesByDistanceToPlayer(EnemyBase a, EnemyBase b)
        {
            float distASq = ((Vector2)a.transform.position - cachedPlayerPos).sqrMagnitude;
            float distBSq = ((Vector2)b.transform.position - cachedPlayerPos).sqrMagnitude;
            return distASq.CompareTo(distBSq);
        }
    }
}
