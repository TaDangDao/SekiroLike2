using UnityEngine;

namespace SekiroLike.Environment
{
    // DayNightCycle rotates the main light and blends ambient/fog colors to simulate time passing.
    public class DayNightCycle : MonoBehaviour
    {
        public Light sun;
        public float dayLengthSeconds = 180f;
        [Range(0f, 1f)] public float timeOfDay = 0.28f;
        public Gradient ambientColor;
        public Gradient fogColor;
        public AnimationCurve sunIntensity = AnimationCurve.EaseInOut(0f, 0.15f, 0.5f, 1.25f);
        public float sunPitchOffset = -90f;
        public bool animate = true;

        void Reset()
        {
            // Reset provides readable default gradients when the component is added in the editor.
            ConfigureDefaultGradients();
        }

        void Awake()
        {
            // Awake ensures runtime-created components still have usable gradients before the first Update.
            if (ambientColor == null || ambientColor.colorKeys.Length == 0)
            {
                ConfigureDefaultGradients();
            }
        }

        void Update()
        {
            // Update advances normalized time and applies lighting every frame.
            if (animate && dayLengthSeconds > 0f)
            {
                timeOfDay = Mathf.Repeat(timeOfDay + Time.deltaTime / dayLengthSeconds, 1f);
            }

            ApplyLighting();
        }

        public void ApplyLighting()
        {
            // ApplyLighting maps normalized time into sun rotation, intensity, ambient color, and fog color.
            float normalizedTime = Mathf.Repeat(timeOfDay, 1f);
            if (sun != null)
            {
                float sunAngle = normalizedTime * 360f + sunPitchOffset;
                sun.transform.rotation = Quaternion.Euler(sunAngle, -35f, 0f);
                sun.intensity = Mathf.Max(0f, sunIntensity.Evaluate(normalizedTime));
            }

            RenderSettings.ambientLight = ambientColor.Evaluate(normalizedTime);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = Mathf.Lerp(0.012f, 0.032f, 1f - Mathf.Abs(normalizedTime - 0.5f) * 2f);
            RenderSettings.fogColor = fogColor.Evaluate(normalizedTime);
        }

        void ConfigureDefaultGradients()
        {
            // ConfigureDefaultGradients defines dawn, noon, dusk, and night colors without external assets.
            ambientColor = new Gradient();
            ambientColor.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.08f, 0.1f, 0.16f), 0f),
                    new GradientColorKey(new Color(0.55f, 0.42f, 0.32f), 0.24f),
                    new GradientColorKey(new Color(0.82f, 0.78f, 0.68f), 0.5f),
                    new GradientColorKey(new Color(0.62f, 0.32f, 0.28f), 0.76f),
                    new GradientColorKey(new Color(0.06f, 0.08f, 0.13f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                });

            fogColor = new Gradient();
            fogColor.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.03f, 0.04f, 0.08f), 0f),
                    new GradientColorKey(new Color(0.62f, 0.44f, 0.32f), 0.25f),
                    new GradientColorKey(new Color(0.55f, 0.72f, 0.78f), 0.5f),
                    new GradientColorKey(new Color(0.48f, 0.22f, 0.28f), 0.76f),
                    new GradientColorKey(new Color(0.02f, 0.03f, 0.07f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                });
        }
    }
}
