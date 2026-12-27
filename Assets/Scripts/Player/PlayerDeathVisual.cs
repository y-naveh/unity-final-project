using System.Collections;
using UnityEngine;

namespace ArenaSurvivor.Player
{
    public class PlayerDeathVisual : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator liveAnimator;

        [Header("Death Frames (0-3)")]
        [SerializeField] private Sprite[] deathFrames = new Sprite[4];
        [Tooltip("Playback rate for the initial breakdown frames 0 -> 1 -> 2 -> 3.")]
        [Range(4f, 20f)] [SerializeField] private float breakdownFps = 9f;
        [Tooltip("Indefinite unscaled-time loop speed alternating frames 2 <-> 3 on the collapsed robot.")]
        [Range(1f, 15f)] [SerializeField] private float sparkLoopFps = 5f;

        private Coroutine deathAnimCoroutine;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (liveAnimator == null) liveAnimator = GetComponentInChildren<Animator>();
        }

        private void OnDisable()
        {
            StopDeathCoroutine();
        }

        public void PlayDeathAnimation()
        {
            StopDeathCoroutine();

            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (liveAnimator == null) liveAnimator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null || deathFrames == null || deathFrames.Length == 0) return;

            if (liveAnimator != null) liveAnimator.enabled = false;
            spriteRenderer.enabled = true;
            spriteRenderer.color = Color.white;

            deathAnimCoroutine = StartCoroutine(DeathAndSparkLoopRoutine());
        }

        public void ResetToLiveVisual()
        {
            StopDeathCoroutine();

            if (liveAnimator != null)
            {
                liveAnimator.enabled = true;
                liveAnimator.Rebind();
                liveAnimator.Update(0f);
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.white;
                spriteRenderer.enabled = true;
            }
        }

        private IEnumerator DeathAndSparkLoopRoutine()
        {
            float breakdownStep = 1f / Mathf.Max(1f, breakdownFps);
            for (int i = 0; i < deathFrames.Length; i++)
            {
                if (spriteRenderer != null && deathFrames[i] != null) spriteRenderer.sprite = deathFrames[i];
                yield return WaitUnscaled(breakdownStep);
            }

            if (deathFrames.Length < 4) yield break;

            // Loop frames 2 <-> 3 in unscaled time so sparks keep crackling even after Time.timeScale = 0
            float sparkStep = 1f / Mathf.Max(0.5f, sparkLoopFps);
            bool showFrameTwo = true;
            while (true)
            {
                Sprite next = showFrameTwo ? deathFrames[2] : deathFrames[3];
                if (spriteRenderer != null && next != null) spriteRenderer.sprite = next;
                showFrameTwo = !showFrameTwo;
                yield return WaitUnscaled(sparkStep);
            }
        }

        private static IEnumerator WaitUnscaled(float seconds)
        {
            float remaining = Mathf.Max(0.01f, seconds);
            while (remaining > 0f)
            {
                remaining -= Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private void StopDeathCoroutine()
        {
            if (deathAnimCoroutine != null)
            {
                StopCoroutine(deathAnimCoroutine);
                deathAnimCoroutine = null;
            }
        }
    }
}
