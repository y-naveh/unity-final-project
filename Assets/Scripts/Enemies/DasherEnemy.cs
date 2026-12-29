using UnityEngine;

namespace ArenaSurvivor.Enemies
{
    public class DasherEnemy : EnemyBase
    {
        private enum DasherState
        {
            Chasing,
            Telegraphing,
            Dashing,
            Cooldown
        }

        [Header("Telegraph")]
        [SerializeField] private LineRenderer telegraphLine;

        private DasherState state = DasherState.Chasing;
        private float stateTimer;
        private Vector2 lockedDashDirection = Vector2.right;

        private float EffectiveDashSpeed => (enemyData != null ? enemyData.dashSpeed : 13.5f) * variantSpeedMultiplier;

        protected override void Awake()
        {
            base.Awake();
            if (telegraphLine == null) telegraphLine = GetComponentInChildren<LineRenderer>();

            if (telegraphLine != null)
            {
                telegraphLine.useWorldSpace = true;
                telegraphLine.positionCount = 2;
                telegraphLine.startWidth = 0.08f;
                telegraphLine.endWidth = 0.02f;
                telegraphLine.sortingOrder = 5;
                telegraphLine.enabled = false;
            }
        }

        protected override void OnEnemyInitialized()
        {
            state = DasherState.Chasing;
            stateTimer = 0f;
            if (telegraphLine != null) telegraphLine.enabled = false;
        }

        protected override void UpdateBehavior(float dt)
        {
            if (playerTarget == null || enemyData == null) return;

            if (state == DasherState.Chasing)
            {
                UpdateFacingDirection(DirectionToPlayer().x);
                if (DistanceToPlayer() <= enemyData.dashTriggerRange) BeginTelegraph();
            }
            else if (state == DasherState.Telegraphing)
            {
                UpdateTelegraphState(dt);
            }
            else if (state == DasherState.Dashing)
            {
                stateTimer -= dt;
                UpdateFacingDirection(lockedDashDirection.x);
                if (stateTimer <= 0f) BeginCooldown();
            }
            else if (state == DasherState.Cooldown)
            {
                stateTimer -= dt;
                if (stateTimer <= 0f) state = DasherState.Chasing;
            }
        }

        private void UpdateTelegraphState(float dt)
        {
            stateTimer -= dt;
            // Track during the first 65% of wind-up, then lock direction for a fair dodge window
            if (stateTimer > enemyData.dashTelegraphDuration * 0.35f)
            {
                lockedDashDirection = DirectionToPlayer();
            }

            UpdateFacingDirection(lockedDashDirection.x);
            UpdateTelegraphLine();

            if (stateTimer <= 0f) BeginDash();
        }

        protected override void FixedUpdateBehavior(float fdt)
        {
            if (enemyData == null || rb == null) return;

            if (state == DasherState.Chasing)
            {
                MoveWithVelocity(DirectionToPlayer() * EffectiveMoveSpeed, fdt, applySeparation: true);
            }
            else if (state == DasherState.Dashing)
            {
                Vector2 prevPos = rb.position;
                float dashSpeed = EffectiveDashSpeed;
                MoveWithVelocity(lockedDashDirection * dashSpeed, fdt, applySeparation: false);

                if (arenaBounds != null && !arenaBounds.IsInside(prevPos + lockedDashDirection * (dashSpeed * fdt), ColliderRadius))
                {
                    BeginCooldown();
                }
            }
        }

        private void BeginTelegraph()
        {
            state = DasherState.Telegraphing;
            stateTimer = enemyData.dashTelegraphDuration;
            lockedDashDirection = DirectionToPlayer();

            if (telegraphLine != null) telegraphLine.enabled = true;
            UpdateTelegraphLine();
        }

        private void BeginDash()
        {
            state = DasherState.Dashing;
            stateTimer = enemyData.dashDuration;
            if (telegraphLine != null) telegraphLine.enabled = false;
        }

        private void BeginCooldown()
        {
            state = DasherState.Cooldown;
            stateTimer = enemyData.dashCooldown;
            if (telegraphLine != null) telegraphLine.enabled = false;
        }

        private void UpdateTelegraphLine()
        {
            if (telegraphLine == null || enemyData == null) return;

            Vector2 start = transform.position;
            Vector2 end = start + lockedDashDirection * (EffectiveDashSpeed * enemyData.dashDuration);
            if (arenaBounds != null) end = arenaBounds.ClampPosition(end, ColliderRadius);

            Color c = enemyData.dashTelegraphColor;
            c.a = 0.6f;
            telegraphLine.startColor = c;
            telegraphLine.endColor = new Color(c.r, c.g, c.b, 0.05f);
            telegraphLine.SetPosition(0, new Vector3(start.x, start.y, 0f));
            telegraphLine.SetPosition(1, new Vector3(end.x, end.y, 0f));
        }
    }
}
