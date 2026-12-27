using System;
using UnityEngine;
using ArenaSurvivor.Core;

namespace ArenaSurvivor.Enemies
{
    public class SpawnIndicator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Color indicatorColor = new Color(1f, 0.2f, 0.22f, 0.92f);
        [Range(0.4f, 2f)] [SerializeField] private float baseScale = 0.95f;

        private float duration = 1f;
        private float elapsed;
        private Action onComplete;
        private bool finished;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        public void Initialize(float warningDuration, Action spawnCallback)
        {
            duration = Mathf.Max(0.1f, warningDuration);
            elapsed = 0f;
            onComplete = spawnCallback;
            finished = false;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = indicatorColor;
                spriteRenderer.sortingOrder = 4;
            }
            transform.localScale = Vector3.one * baseScale * 0.65f;
        }

        public void Cancel()
        {
            finished = true;
            onComplete = null;
            Destroy(gameObject);
        }

        private void Update()
        {
            if (finished) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);

            float pulse = Mathf.Sin(progress * Mathf.PI * 6f) * 0.12f;
            float scale = Mathf.Lerp(0.65f, 1.15f, progress) * baseScale + pulse;
            transform.localScale = Vector3.one * Mathf.Max(0.1f, scale);

            if (spriteRenderer != null)
            {
                Color c = indicatorColor;
                c.a = Mathf.Lerp(0.55f, 1f, progress);
                spriteRenderer.color = c;
            }

            if (elapsed >= duration)
            {
                finished = true;
                Action callback = onComplete;
                onComplete = null;
                callback?.Invoke();
                Destroy(gameObject);
            }
        }
    }
}
