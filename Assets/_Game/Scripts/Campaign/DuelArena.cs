using UnityEngine;

namespace SekiroLike.Campaign
{
    // Only the selected region's prefab and its dependencies are loaded for a duel.
    public sealed class DuelArena : MonoBehaviour
    {
        public Material sky;
        public Color ambient, sunlight;
        public float intensity;
        public Vector3 sunAngles;
        public ParticleSystem weather;

        void Awake()
        {
            if (!weather || GameGraphics.Tier != 0) return;
            var emission=weather.emission;
            emission.rateOverTimeMultiplier *= .35f;
        }

        public static string AssetName(string region) => region == "iron_gate" ? "Courtyard" : "Duel_" + region;

        public static GameObject Load(string region)
        {
            var prefab = Resources.Load<GameObject>("Baked/" + AssetName(region));
            if (prefab) return prefab;
            Debug.LogWarning($"Missing duel arena for {region}. Using Iron Gate.");
            return Resources.Load<GameObject>("Baked/Courtyard");
        }
    }
}
