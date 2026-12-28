using UnityEngine;

namespace ArenaSurvivor.Core
{
    [RequireComponent(typeof(Camera))]
    public class CameraController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform target;
        [SerializeField] private ArenaBounds arenaBounds;
        [SerializeField] private GameBalanceConfig balanceConfig;

        private Camera cam;
        private float shakeTimer;
        private float shakeDuration;
        private float shakeIntensity;
        private Vector3 basePosition;

        private void Awake()
        {
            if (cam == null) cam = GetComponent<Camera>();
            ApplyCameraSize();
            basePosition = transform.position;
        }

        private void OnValidate()
        {
            if (cam == null) cam = GetComponent<Camera>();
        }

        private void OnEnable()
        {
            GameEvents.OnCameraShakeRequested += HandleCameraShake;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnCameraShakeRequested -= HandleCameraShake;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.MainMenu)
            {
                shakeTimer = 0f;
                shakeIntensity = 0f;
            }
        }

        private void ApplyCameraSize()
        {
            if (cam != null && balanceConfig != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = balanceConfig.cameraOrthographicSize;
            }
        }

        private void HandleCameraShake(float intensity, float duration)
        {
            if (balanceConfig != null && !balanceConfig.enableCameraShake) return;
            if (intensity <= 0f || duration <= 0f) return;

            shakeIntensity = Mathf.Max(shakeIntensity, intensity);
            shakeDuration = Mathf.Max(duration, 0.01f);
            shakeTimer = Mathf.Max(shakeTimer, duration);
        }

        private void LateUpdate()
        {
            ApplyCameraSize();

            Vector3 desired = target != null
                ? new Vector3(target.position.x, target.position.y, transform.position.z)
                : basePosition;
            desired = ClampToArenaBounds(desired);

            float smoothness = balanceConfig != null ? balanceConfig.cameraFollowSmoothness : 8f;
            basePosition = Vector3.Lerp(basePosition, desired, 1f - Mathf.Exp(-smoothness * Time.unscaledDeltaTime));
            basePosition.z = transform.position.z;

            transform.position = basePosition + ComputeShakeOffset();
        }

        private Vector3 ClampToArenaBounds(Vector3 desired)
        {
            if (arenaBounds == null || cam == null) return desired;

            float halfCamH = cam.orthographicSize;
            float halfCamW = halfCamH * cam.aspect;

            if (arenaBounds.UseFullArtBackground)
            {
                Bounds bg = arenaBounds.BackgroundBounds;
                float minX = bg.min.x + halfCamW;
                float maxX = bg.max.x - halfCamW;
                float minY = bg.min.y + halfCamH;
                float maxY = bg.max.y - halfCamH;

                desired.x = minX <= maxX ? Mathf.Clamp(desired.x, minX, maxX) : bg.center.x;
                desired.y = minY <= maxY ? Mathf.Clamp(desired.y, minY, maxY) : bg.center.y;
                return desired;
            }

            float margin = balanceConfig != null ? balanceConfig.cameraMarginBeyondWalls : 1.5f;
            float wallThick = balanceConfig != null ? balanceConfig.wallThickness : 1.2f;

            float clampX = Mathf.Max(0f, arenaBounds.HalfWidth + wallThick + margin - halfCamW);
            float clampY = Mathf.Max(0f, arenaBounds.HalfHeight + wallThick + margin - halfCamH);

            Vector2 center = arenaBounds.Center;
            desired.x = Mathf.Clamp(desired.x, center.x - clampX, center.x + clampX);
            desired.y = Mathf.Clamp(desired.y, center.y - clampY, center.y + clampY);
            return desired;
        }

        private Vector3 ComputeShakeOffset()
        {
            if (shakeTimer <= 0f) return Vector3.zero;

            shakeTimer -= Time.unscaledDeltaTime;
            float falloff = Mathf.Clamp01(shakeTimer / Mathf.Max(0.01f, shakeDuration));
            Vector2 rand = Random.insideUnitCircle * (shakeIntensity * falloff);
            if (shakeTimer <= 0f) shakeIntensity = 0f;
            return new Vector3(rand.x, rand.y, 0f);
        }
    }
}
