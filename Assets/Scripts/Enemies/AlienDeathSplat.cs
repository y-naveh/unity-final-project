using UnityEngine;

namespace ArenaSurvivor.Enemies
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class AlienDeathSplat : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;

        private Sprite[] frames;
        private float frameDuration;
        private float timer;
        private int currentFrame;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            enabled = false;
        }

        public void Play(
            Vector3 position,
            Sprite[] splatFrames,
            float fps,
            float alpha,
            float scale,
            bool flipX,
            int sortingOrder)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null || splatFrames == null || splatFrames.Length == 0) return;

            frames = splatFrames;
            frameDuration = 1f / Mathf.Max(1f, fps);
            currentFrame = 0;
            timer = 0f;

            // Keep 0-degree rotation so the 3/4 top-down puddle perspective stays consistent
            transform.position = new Vector3(position.x, position.y, 0f);
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one * Mathf.Max(0.1f, scale);

            spriteRenderer.sprite = frames[0];
            spriteRenderer.flipX = flipX;
            spriteRenderer.sortingOrder = sortingOrder;
            spriteRenderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));

            gameObject.SetActive(true);
            enabled = frames.Length > 1;
        }

        public void Hide()
        {
            enabled = false;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0 || spriteRenderer == null)
            {
                enabled = false;
                return;
            }

            timer += Time.deltaTime;
            if (timer < frameDuration) return;

            timer -= frameDuration;
            currentFrame++;

            if (currentFrame >= frames.Length - 1)
            {
                spriteRenderer.sprite = frames[frames.Length - 1];
                // Freeze permanently on final puddle frame and disable Update for zero idle CPU cost
                enabled = false;
                return;
            }

            spriteRenderer.sprite = frames[currentFrame];
        }
    }
}
