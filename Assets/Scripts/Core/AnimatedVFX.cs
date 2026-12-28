using UnityEngine;

namespace ArenaSurvivor.Core
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class AnimatedVFX : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Space]
        [Header("Playback")]
        [SerializeField] private string finishStateName = AnimationNames.EggExplosionState;
        [Min(0.05f)] [SerializeField] private float fallbackLifetime = 0.4f;

        private float elapsed;
        private float clipDuration = -1f;

        private void Awake()
        {
            CacheComponents();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
                if (clips != null && clips.Length > 0 && clips[0] != null)
                {
                    clipDuration = clips[0].length;
                }
            }
        }

        private void OnValidate()
        {
            CacheComponents();
            fallbackLifetime = Mathf.Max(0.05f, fallbackLifetime);
        }

        private void CacheComponents()
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        }

        // Scales one sprite frame to span the exact world diameter (e.g., eggExplosionRadius * 2)
        public void SetWorldDiameter(float worldDiameter)
        {
            float targetDiameter = Mathf.Max(0.2f, worldDiameter);
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

            float baseWidth = spriteRenderer != null && spriteRenderer.sprite != null
                ? Mathf.Max(0.05f, spriteRenderer.sprite.bounds.size.x)
                : 1f;

            float scale = targetDiameter / baseWidth;
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;

            if (UtilityFunctions.IsAnimationFinished(animator, finishStateName))
            {
                Destroy(gameObject);
                return;
            }

            float maxLife = clipDuration > 0f ? clipDuration + 0.05f : fallbackLifetime;
            if (elapsed >= maxLife) Destroy(gameObject);
        }
    }
}
