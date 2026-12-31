using UnityEngine;

namespace ArenaSurvivor.Core
{
    public class ArenaBounds : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private GameBalanceConfig balanceConfig;

        [Header("Arena Visuals")]
        [SerializeField] private SpriteRenderer floorRenderer;
        [SerializeField] private Transform wallsParent;

        public float Width => balanceConfig != null ? Mathf.Max(6f, balanceConfig.arenaWidth) : 41.91f;
        public float Height => balanceConfig != null ? Mathf.Max(6f, balanceConfig.arenaHeight) : 24.09f;
        public float HalfWidth => Width * 0.5f;
        public float HalfHeight => Height * 0.5f;
        public Vector2 Center => transform.position;
        public Bounds PlayableBounds => new Bounds(transform.position, new Vector3(Width, Height, 1f));
        public bool UseFullArtBackground => balanceConfig != null && balanceConfig.useFullArtBackground;

        public Bounds BackgroundBounds
        {
            get
            {
                Vector2 offset = balanceConfig != null ? balanceConfig.arenaBackgroundOffset : Vector2.zero;
                Vector2 size = balanceConfig != null ? balanceConfig.arenaBackgroundSize : new Vector2(Width, Height);
                return new Bounds(Center + offset, new Vector3(Mathf.Max(Width, size.x), Mathf.Max(Height, size.y), 1f));
            }
        }

        private void Awake()
        {
            RebuildArenaGeometry();
        }

        public void RebuildArenaGeometry()
        {
            float width = Width;
            float height = Height;
            float thickness = balanceConfig != null ? Mathf.Max(0.2f, balanceConfig.wallThickness) : 1.2f;

            UpdateFloor(width, height);
            UpdateWalls(width, height, thickness);
        }

        private void UpdateFloor(float width, float height)
        {
            if (floorRenderer == null)
            {
                Transform existing = transform.Find("ArenaFloor");
                if (existing != null) floorRenderer = existing.GetComponent<SpriteRenderer>();
            }
            if (floorRenderer == null) return;

            floorRenderer.sortingOrder = -100;
            if (balanceConfig != null)
            {
                floorRenderer.color = balanceConfig.arenaFloorColor;
                if (balanceConfig.arenaSpriteMaterial != null) floorRenderer.sharedMaterial = balanceConfig.arenaSpriteMaterial;
                if (balanceConfig.arenaFloorSprite != null) floorRenderer.sprite = balanceConfig.arenaFloorSprite;
            }

            if (floorRenderer.sprite != null)
            {
                if (UseFullArtBackground)
                {
                    ApplyFullArtFloor();
                }
                else
                {
                    floorRenderer.drawMode = SpriteDrawMode.Tiled;
                    floorRenderer.size = new Vector2(width, height);
                    floorRenderer.transform.localScale = Vector3.one;
                    floorRenderer.transform.localPosition = Vector3.zero;
                }
            }
        }

        private void ApplyFullArtFloor()
        {
            floorRenderer.drawMode = SpriteDrawMode.Simple;
            Vector2 offset = balanceConfig != null ? balanceConfig.arenaBackgroundOffset : Vector2.zero;
            Vector2 targetSize = balanceConfig != null ? balanceConfig.arenaBackgroundSize : new Vector2(59.4f, 44.55f);
            Vector2 spriteSize = floorRenderer.sprite.bounds.size;

            float sx = spriteSize.x > 0.01f ? targetSize.x / spriteSize.x : 1f;
            float sy = spriteSize.y > 0.01f ? targetSize.y / spriteSize.y : 1f;
            floorRenderer.transform.localScale = new Vector3(sx, sy, 1f);
            floorRenderer.transform.localPosition = new Vector3(offset.x, offset.y, 0f);
        }

        private void UpdateWalls(float width, float height, float thickness)
        {
            if (wallsParent == null) wallsParent = transform.Find("Walls");
            if (wallsParent == null) return;

            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float horizWidth = width + thickness * 2f;

            ConfigureWall("Wall_Top", new Vector2(0f, halfH + thickness * 0.5f), new Vector2(horizWidth, thickness));
            ConfigureWall("Wall_Bottom", new Vector2(0f, -(halfH + thickness * 0.5f)), new Vector2(horizWidth, thickness));
            ConfigureWall("Wall_Left", new Vector2(-(halfW + thickness * 0.5f), 0f), new Vector2(thickness, height));
            ConfigureWall("Wall_Right", new Vector2(halfW + thickness * 0.5f, 0f), new Vector2(thickness, height));
        }

        private void ConfigureWall(string wallName, Vector2 localPos, Vector2 size)
        {
            Transform wallTransform = wallsParent.Find(wallName);
            if (wallTransform == null) return;

            wallTransform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
            wallTransform.localRotation = Quaternion.identity;

            if (wallTransform.TryGetComponent(out BoxCollider2D col))
            {
                col.isTrigger = false;
                col.size = size;
            }

            if (wallTransform.TryGetComponent(out SpriteRenderer sr))
            {
                if (UseFullArtBackground)
                {
                    sr.enabled = false;
                    return;
                }

                sr.enabled = true;
                sr.sortingOrder = -50;
                if (balanceConfig != null)
                {
                    sr.color = balanceConfig.arenaWallColor;
                    if (balanceConfig.arenaSpriteMaterial != null) sr.sharedMaterial = balanceConfig.arenaSpriteMaterial;
                    if (balanceConfig.arenaWallSprite != null) sr.sprite = balanceConfig.arenaWallSprite;
                }
                if (sr.sprite != null)
                {
                    sr.drawMode = SpriteDrawMode.Sliced;
                    sr.size = size;
                    wallTransform.localScale = Vector3.one;
                }
            }
        }

        public Vector2 ClampPosition(Vector2 position, float padding = 0.5f)
        {
            Vector2 center = Center;
            float maxX = Mathf.Max(0.1f, HalfWidth - padding);
            float maxY = Mathf.Max(0.1f, HalfHeight - padding);

            return new Vector2(
                Mathf.Clamp(position.x, center.x - maxX, center.x + maxX),
                Mathf.Clamp(position.y, center.y - maxY, center.y + maxY)
            );
        }

        public bool IsInside(Vector2 position, float padding = 0f)
        {
            Vector2 center = Center;
            return Mathf.Abs(position.x - center.x) <= HalfWidth - padding &&
                   Mathf.Abs(position.y - center.y) <= HalfHeight - padding;
        }

        // Ray-box slab intersection clipping a beam cleanly to the arena inner walls
        public Vector2 ComputeRayEndPoint(Vector2 origin, Vector2 direction, float maxLength = float.MaxValue)
        {
            if (direction.sqrMagnitude < 0.0001f) return origin;

            Vector2 normDir = direction.normalized;
            Vector2 center = Center;
            float minX = center.x - HalfWidth;
            float maxX = center.x + HalfWidth;
            float minY = center.y - HalfHeight;
            float maxY = center.y + HalfHeight;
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

        public Vector2 GetRandomPointInside(float wallMargin = 1.2f)
        {
            Vector2 center = Center;
            float rangeX = Mathf.Max(0.5f, HalfWidth - wallMargin);
            float rangeY = Mathf.Max(0.5f, HalfHeight - wallMargin);
            return new Vector2(
                center.x + Random.Range(-rangeX, rangeX),
                center.y + Random.Range(-rangeY, rangeY)
            );
        }

        public Vector2 GetRandomPointInRing(
            Vector2 centerPos,
            float minDistance,
            float maxDistance,
            float wallMargin = 1.2f,
            int maxAttempts = 20)
        {
            float clampedMin = Mathf.Max(0.5f, minDistance);
            float clampedMax = Mathf.Max(clampedMin + 0.5f, maxDistance);
            float minSq = clampedMin * clampedMin;
            float maxSq = clampedMax * clampedMax;

            for (int i = 0; i < maxAttempts; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float radius = Mathf.Sqrt(Random.Range(minSq, maxSq));
                Vector2 candidate = centerPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (IsInside(candidate, wallMargin)) return candidate;
            }

            return GetRandomPointAwayFrom(centerPos, clampedMin, wallMargin, maxAttempts);
        }

        public Vector2 GetRandomPointAwayFrom(Vector2 avoidPosition, float minDistance, float wallMargin = 1.2f, int maxAttempts = 20)
        {
            float minDistSq = minDistance * minDistance;
            Vector2 best = GetRandomPointInside(wallMargin);
            float bestDistSq = (best - avoidPosition).sqrMagnitude;

            if (bestDistSq >= minDistSq) return best;

            for (int i = 0; i < maxAttempts; i++)
            {
                Vector2 candidate = GetRandomPointInside(wallMargin);
                float distSq = (candidate - avoidPosition).sqrMagnitude;
                if (distSq >= minDistSq) return candidate;

                if (distSq > bestDistSq)
                {
                    bestDistSq = distSq;
                    best = candidate;
                }
            }

            return best;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.75f);
            Gizmos.DrawWireCube(transform.position, new Vector3(Width, Height, 0.1f));
        }
    }
}
