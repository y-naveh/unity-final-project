using UnityEngine;
using ArenaSurvivor.Core;

namespace ArenaSurvivor.Player
{
    [RequireComponent(typeof(LineRenderer))]
    public class RangeIndicator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WeaponOrbitController weaponOrbitController;
        [SerializeField] private Material dashedRingMaterial;

        [Header("Appearance")]
        [Tooltip("Toggle visibility of the weapon range ring around the player.")]
        [SerializeField] private bool showRangeIndicator = true;
        [Tooltip("Subtle color and transparency of the dashed range ring.")]
        [SerializeField] private Color ringColor = new Color(0.82f, 0.94f, 1f, 0.22f);
        [Tooltip("Thickness of the dashed range ring in world units.")]
        [Range(0.01f, 0.15f)] [SerializeField] private float ringWidth = 0.045f;
        [Tooltip("Number of crisp dashes evenly spaced around the ring.")]
        [Range(8, 96)] [SerializeField] private int dashCount = 36;
        [Tooltip("Slow rotation speed in degrees per second (0 = static).")]
        [Range(-90f, 90f)] [SerializeField] private float rotationSpeed = 8f;
        [Range(32, 128)] [SerializeField] private int circleSegments = 72;

        private LineRenderer lineRenderer;
        private float lastRadius = -1f;
        private int lastSegments = -1;
        private int lastDashCount = -1;

        private void Awake()
        {
            lineRenderer = GetComponent<LineRenderer>();
            if (weaponOrbitController == null) weaponOrbitController = GetComponentInParent<WeaponOrbitController>();

            if (dashedRingMaterial != null) lineRenderer.sharedMaterial = dashedRingMaterial;

            lineRenderer.useWorldSpace = false;
            lineRenderer.loop = false;
            lineRenderer.sortingOrder = -20;
            lineRenderer.textureMode = LineTextureMode.Stretch;
            lineRenderer.alignment = LineAlignment.TransformZ;

            ApplyAppearanceAndGeometry(force: true);
        }

        private void LateUpdate()
        {
            if (lineRenderer == null) return;

            GameState state = GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.Playing;
            bool hiddenByState = state == GameState.MainMenu || state == GameState.PlayerDying ||
                                 state == GameState.GameOver || state == GameState.Victory;
            bool visible = showRangeIndicator && !hiddenByState;

            lineRenderer.enabled = visible;
            if (!visible) return;

            if (Mathf.Abs(rotationSpeed) > 0.001f)
            {
                transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);
            }

            ApplyAppearanceAndGeometry(force: false);
        }

        private void ApplyAppearanceAndGeometry(bool force)
        {
            lineRenderer.startColor = ringColor;
            lineRenderer.endColor = ringColor;
            lineRenderer.startWidth = ringWidth;
            lineRenderer.endWidth = ringWidth;

            float targetRadius = weaponOrbitController != null ? weaponOrbitController.ActiveWeaponRange : 4.4f;
            int segments = Mathf.Clamp(circleSegments, 32, 128);
            int dashes = Mathf.Clamp(dashCount, 8, 96);

            if (force || dashes != lastDashCount)
            {
                lastDashCount = dashes;
                // Stretch maps U across [0, 1] over the closed perimeter, so scaling U by dashCount yields exact even dashes
                lineRenderer.textureMode = LineTextureMode.Stretch;
                lineRenderer.textureScale = new Vector2(dashes, 1f);
            }

            if (!force && Mathf.Approximately(targetRadius, lastRadius) && segments == lastSegments) return;

            lastRadius = targetRadius;
            lastSegments = segments;
            lineRenderer.positionCount = segments + 1;

            float step = Mathf.PI * 2f / segments;
            for (int i = 0; i <= segments; i++)
            {
                float angle = step * i;
                lineRenderer.SetPosition(i, new Vector3(Mathf.Cos(angle) * targetRadius, Mathf.Sin(angle) * targetRadius, 0f));
            }
        }
    }
}
