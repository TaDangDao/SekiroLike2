using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SekiroLike
{
    public static class GameGraphics
    {
        const string Preference = "SekiroLike.GraphicsTier";
        static RenderPipelineAsset previous;
        static UniversalRenderPipelineAsset runtime;
        static float shadowRange;

        public static int Tier { get; private set; } = 2;
        public static float FoliageThreshold => Tier == 0 ? 0 : Tier == 1 ? 21 : 30;
        public static LightShadows Shadows => Tier == 0 ? LightShadows.None :
            Tier == 1 ? LightShadows.Hard : LightShadows.Soft;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            previous = QualitySettings.renderPipeline;
            var source = (previous ? previous : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            if (source != null)
            {
                runtime = Object.Instantiate(source);
                runtime.hideFlags = HideFlags.DontSave;
                shadowRange = source.shadowDistance;
                QualitySettings.renderPipeline = runtime;
                Application.quitting += Restore;
            }
            Apply(PlayerPrefs.GetInt(Preference, 2));
        }

        static void Restore()
        {
            Application.quitting -= Restore;
            if (QualitySettings.renderPipeline == runtime) QualitySettings.renderPipeline = previous;
            Object.Destroy(runtime);
            runtime = null;
        }

        public static void Apply(int tier)
        {
            Tier = Mathf.Clamp(tier, 0, 2);
            if (!runtime) return;
            runtime.renderScale = Tier == 0 ? .7f : Tier == 1 ? .85f : 1f;
            runtime.shadowDistance = Tier == 0 ? 0 : Tier == 1 ? Mathf.Min(30, shadowRange) : shadowRange;
        }

        public static void Select(int tier)
        {
            Apply(tier);
            PlayerPrefs.SetInt(Preference, Tier);
            PlayerPrefs.Save();
        }
    }
}
