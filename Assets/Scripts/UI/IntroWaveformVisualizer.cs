using UnityEngine;
using UnityEngine.UI;
using ArenaSurvivor.Audio;

namespace ArenaSurvivor.UI
{
    public class IntroWaveformVisualizer : MonoBehaviour
    {
        [Header("Bars (16 Equalizer Rects)")]
        [SerializeField] private RectTransform[] barRects;
        [SerializeField] private Image[] barImages;

        [Header("Visual Tuning")]
        [Range(0.04f, 0.25f)] [SerializeField] private float minBarHeight = 0.07f;
        [Range(4f, 35f)] [SerializeField] private float riseSpeed = 24f;
        [Range(2f, 25f)] [SerializeField] private float fallSpeed = 10f;
        [SerializeField] private Color lowLevelColor = new Color(0.14f, 0.88f, 0.72f, 0.92f);
        [SerializeField] private Color highLevelColor = new Color(0.55f, 1f, 0.96f, 1f);

        private float[] rawLevels;
        private float[] smoothedLevels;
        private bool isVisualizing;

        private void Awake()
        {
            EnsureBuffers();
            ResetBars();
        }

        public void SetVisualizing(bool active)
        {
            isVisualizing = active;
            EnsureBuffers();
            if (!active) ResetBars();
        }

        private void Update()
        {
            if (!isVisualizing || barRects == null || barRects.Length == 0) return;

            EnsureBuffers();
            SampleAudioLevels();
            ApplyBarHeights(Time.unscaledDeltaTime);
        }

        private void EnsureBuffers()
        {
            int count = barRects != null ? barRects.Length : 0;
            if (count <= 0) return;
            if (rawLevels == null || rawLevels.Length != count)
            {
                rawLevels = new float[count];
                smoothedLevels = new float[count];
            }
        }

        private void SampleAudioLevels()
        {
            if (AudioManager.Instance != null && AudioManager.Instance.IsVoicePlaying)
            {
                AudioManager.Instance.GetVoiceSpectrumBarLevels(rawLevels);
                return;
            }

            // Gentle fallback wave if the intro voice clip is unassigned in the Inspector
            float t = Time.unscaledTime;
            for (int i = 0; i < rawLevels.Length; i++)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(t * 9f + i * 0.65f);
                float env = 0.5f + 0.5f * Mathf.Sin(((i + 0.5f) / rawLevels.Length) * Mathf.PI);
                rawLevels[i] = wave * env * 0.45f;
            }
        }

        private void ApplyBarHeights(float dt)
        {
            for (int i = 0; i < barRects.Length; i++)
            {
                float target = Mathf.Clamp(rawLevels[i], minBarHeight, 1f);
                float speed = target > smoothedLevels[i] ? riseSpeed : fallSpeed;
                smoothedLevels[i] = Mathf.MoveTowards(smoothedLevels[i], target, speed * dt);

                if (barRects[i] != null)
                {
                    barRects[i].localScale = new Vector3(1f, smoothedLevels[i], 1f);
                }

                if (barImages != null && i < barImages.Length && barImages[i] != null)
                {
                    barImages[i].color = Color.Lerp(lowLevelColor, highLevelColor, smoothedLevels[i]);
                }
            }
        }

        private void ResetBars()
        {
            if (barRects == null) return;
            for (int i = 0; i < barRects.Length; i++)
            {
                if (smoothedLevels != null && i < smoothedLevels.Length) smoothedLevels[i] = minBarHeight;
                if (barRects[i] != null) barRects[i].localScale = new Vector3(1f, minBarHeight, 1f);
                if (barImages != null && i < barImages.Length && barImages[i] != null) barImages[i].color = lowLevelColor;
            }
        }
    }
}
