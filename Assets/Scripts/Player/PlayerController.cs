using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using ArenaSurvivor.Core;

namespace ArenaSurvivor.Player
{
    /// <summary>
    /// Reads New Input System movement and Thruster Dash input in Update and drives Rigidbody2D physics velocity in FixedUpdate.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private PlayerConfig playerConfig;
        [SerializeField] private ArenaBounds arenaBounds;

        [Space]
        [Header("Visuals & Thruster Dash")]
        [SerializeField] private Transform visualTransform;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private TrailRenderer dashTrailRenderer;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private ParticleSpawner particleSpawner;
        [Tooltip("Emit a subtle cyan spark burst from ParticleSpawner when a Thruster Dash starts.")]
        [SerializeField] private bool spawnDashStartBurst = true;

        private const float MinDashRecoverySeconds = 0.05f;

        private Rigidbody2D rb;
        private Vector2 moveInput;
        private Vector2 currentVelocity;
        private Vector2 lastMoveDirection = Vector2.right;
        private Vector2 dashDirection = Vector2.right;
        private bool isDashing;
        private bool canDash = true;
        private Coroutine dashCoroutine;

        public PlayerConfig Config => playerConfig;
        public float ColliderRadius => playerConfig != null ? playerConfig.colliderRadius : 0.45f;
        public float BonusMoveSpeed { get; private set; }
        public float CurrentMoveSpeed => (playerConfig != null ? playerConfig.moveSpeed : 7.2f) + BonusMoveSpeed;
        public bool IsDashing => isDashing;

        private void Awake()
        {
            CacheComponents();
            if (rb != null)
            {
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
            }
            ConfigureDashTrail();
        }

        private void OnValidate()
        {
            CacheComponents();
        }

        private void OnDisable()
        {
            CancelActiveDash();
        }

        private void CacheComponents()
        {
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (visualTransform == null && spriteRenderer != null) visualTransform = spriteRenderer.transform;
            if (dashTrailRenderer == null) dashTrailRenderer = GetComponentInChildren<TrailRenderer>();
            if (playerHealth == null) playerHealth = GetComponent<PlayerHealth>();
            if (particleSpawner == null) particleSpawner = GetComponent<ParticleSpawner>();
        }

        /// <summary>Centers the robot in the arena and resets movement, dash state, and visuals for a fresh run.</summary>
        public void ResetPlayer()
        {
            CancelActiveDash();

            Vector3 spawnPos = arenaBounds != null ? (Vector3)arenaBounds.Center : Vector3.zero;
            spawnPos.z = 0f;
            transform.position = spawnPos;
            currentVelocity = Vector2.zero;
            moveInput = Vector2.zero;
            lastMoveDirection = Vector2.right;
            dashDirection = Vector2.right;
            BonusMoveSpeed = 0f;

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.position = spawnPos;
            }

            if (spriteRenderer != null) spriteRenderer.flipX = false;
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.enabled = true;
                animator.SetBool(AnimationNames.PlayerIsMovingHash, false);
            }
            if (visualTransform != null) visualTransform.localRotation = Quaternion.identity;
            ConfigureDashTrail();
        }

        /// <summary>Halts robot movement and active dash immediately when player HP reaches zero.</summary>
        public void StopMovementImmediate()
        {
            CancelActiveDash();
            moveInput = Vector2.zero;
            currentVelocity = Vector2.zero;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            if (visualTransform != null) visualTransform.localRotation = Quaternion.identity;
            SetMovingAnimation(false);
        }

        /// <summary>Adds bonus move speed from upgrades up to PlayerConfig.maxMoveSpeed.</summary>
        public void ApplyMoveSpeedUpgrade(float speedBonus)
        {
            if (speedBonus <= 0f) return;

            float baseSpeed = playerConfig != null ? playerConfig.moveSpeed : 7.2f;
            float maxSpeed = playerConfig != null ? Mathf.Max(baseSpeed, playerConfig.maxMoveSpeed) : 14f;
            BonusMoveSpeed = Mathf.Min(maxSpeed - baseSpeed, BonusMoveSpeed + speedBonus);
        }

        private void Update()
        {
            if (!HandleInput()) return;
            UpdateVisuals();
        }

        private bool HandleInput()
        {
            bool isAlive = playerHealth == null || !playerHealth.IsDead;
            bool canMove = isAlive && (GameManager.Instance == null || GameManager.Instance.IsPlaying);
            if (!canMove)
            {
                moveInput = Vector2.zero;
                SetMovingAnimation(false);
                if (visualTransform != null && GameManager.Instance != null &&
                    (GameManager.Instance.CurrentState == GameState.PlayerDying || GameManager.Instance.CurrentState == GameState.GameOver))
                {
                    visualTransform.localRotation = Quaternion.identity;
                }
                return false;
            }

            moveInput = InputHelper.GetMoveInput();
            if (moveInput.sqrMagnitude > 0.01f) lastMoveDirection = moveInput.normalized;

            if (canDash && !isDashing && InputHelper.WasDashPressed() && !IsPointerOverUI())
            {
                StartThrusterDash();
            }

            return true;
        }

        private void StartThrusterDash()
        {
            if (moveInput.sqrMagnitude > 0.01f)
            {
                dashDirection = moveInput.normalized;
            }
            else if (lastMoveDirection.sqrMagnitude > 0.01f)
            {
                dashDirection = lastMoveDirection.normalized;
            }
            else
            {
                dashDirection = (spriteRenderer != null && spriteRenderer.flipX) ? Vector2.left : Vector2.right;
            }

            dashCoroutine = StartCoroutine(ThrusterDashRoutine());
        }

        private IEnumerator ThrusterDashRoutine()
        {
            canDash = false;
            isDashing = true;

            float duration = playerConfig != null ? Mathf.Clamp(playerConfig.dashDuration, 0.08f, 0.5f) : 0.18f;
            float cooldown = playerConfig != null ? Mathf.Max(duration, playerConfig.dashCooldown) : 1.2f;
            float invulnDuration = playerConfig != null ? Mathf.Max(duration, playerConfig.dashInvulnerabilityDuration) : 0.22f;
            Color trailCol = playerConfig != null ? playerConfig.dashTrailColor : new Color(0.28f, 0.86f, 1f, 0.9f);

            if (playerHealth != null) playerHealth.GrantDashInvulnerability(invulnDuration);
            ConfigureDashTrail();
            if (dashTrailRenderer != null) dashTrailRenderer.emitting = true;
            if (spawnDashStartBurst && particleSpawner != null) particleSpawner.SpawnParticles(transform.position, trailCol);

            yield return new WaitForSeconds(duration);

            isDashing = false;
            if (dashTrailRenderer != null) dashTrailRenderer.emitting = false;

            float remainingCooldown = Mathf.Max(MinDashRecoverySeconds, cooldown - duration);
            yield return new WaitForSeconds(remainingCooldown);

            canDash = true;
            dashCoroutine = null;
        }

        private void CancelActiveDash()
        {
            if (dashCoroutine != null)
            {
                StopCoroutine(dashCoroutine);
                dashCoroutine = null;
            }
            isDashing = false;
            canDash = true;
            if (dashTrailRenderer != null)
            {
                dashTrailRenderer.Clear();
                dashTrailRenderer.emitting = false;
            }
        }

        private void ConfigureDashTrail()
        {
            if (dashTrailRenderer == null) return;

            float trailTime = playerConfig != null ? Mathf.Clamp(playerConfig.dashTrailTime, 0.05f, 0.6f) : 0.24f;
            Color baseCol = playerConfig != null ? playerConfig.dashTrailColor : new Color(0.28f, 0.86f, 1f, 0.9f);

            dashTrailRenderer.time = trailTime;
            dashTrailRenderer.sortingOrder = 11;
            dashTrailRenderer.emitting = isDashing;

            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(baseCol, 0f),
                    new GradientColorKey(new Color(baseCol.r * 0.45f, baseCol.g * 0.65f, 1f), 0.55f),
                    new GradientColorKey(new Color(0.08f, 0.35f, 0.9f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(baseCol.a, 0f),
                    new GradientAlphaKey(baseCol.a * 0.42f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            dashTrailRenderer.colorGradient = gradient;
        }

        private void UpdateVisuals()
        {
            Vector2 activeDir = isDashing ? dashDirection : moveInput;
            bool isMoving = activeDir.sqrMagnitude > 0.01f;

            if (spriteRenderer != null && Mathf.Abs(activeDir.x) > 0.05f)
            {
                spriteRenderer.flipX = activeDir.x < 0f;
            }

            SetMovingAnimation(isMoving);

            if (visualTransform == null) return;
            float maxTilt = playerConfig != null ? playerConfig.walkTiltAngle : 4f;
            float tiltLerp = playerConfig != null ? playerConfig.walkTiltLerpSpeed : 14f;
            float tilt = isMoving ? -activeDir.x * maxTilt : 0f;
            visualTransform.localRotation = Quaternion.Lerp(
                visualTransform.localRotation,
                Quaternion.Euler(0f, 0f, tilt),
                Time.deltaTime * tiltLerp
            );
        }

        private void FixedUpdate()
        {
            MoveCharacter(Time.fixedDeltaTime);
        }

        private void MoveCharacter(float fdt)
        {
            if (rb == null) return;

            bool isAlive = playerHealth == null || !playerHealth.IsDead;
            bool canMove = isAlive && (GameManager.Instance == null || GameManager.Instance.IsPlaying);
            if (!canMove)
            {
                currentVelocity = Vector2.zero;
                rb.linearVelocity = Vector2.zero;
                return;
            }

            if (isDashing)
            {
                float speedAdvantage = playerConfig != null ? playerConfig.minDashSpeedAdvantage : 2f;
                float dashSpd = playerConfig != null ? Mathf.Max(CurrentMoveSpeed + speedAdvantage, playerConfig.dashSpeed) : 20f;
                currentVelocity = dashDirection * dashSpd;
            }
            else
            {
                float accel = playerConfig != null ? playerConfig.acceleration : 30f;
                float decel = playerConfig != null ? playerConfig.deceleration : 28f;
                float rate = moveInput.sqrMagnitude > 0.01f ? accel : decel;
                currentVelocity = Vector2.MoveTowards(currentVelocity, moveInput * CurrentMoveSpeed, rate * fdt);
            }

            rb.linearVelocity = currentVelocity;

            if (arenaBounds != null)
            {
                Vector2 nextPos = rb.position + currentVelocity * fdt;
                Vector2 clamped = arenaBounds.ClampPosition(nextPos, ColliderRadius);
                if ((clamped - nextPos).sqrMagnitude > 0.0001f) rb.position = clamped;
            }
        }

        private static bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private void SetMovingAnimation(bool isMoving)
        {
            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null)
            {
                animator.SetBool(AnimationNames.PlayerIsMovingHash, isMoving);
            }
        }
    }
}
