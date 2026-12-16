using UnityEngine;

namespace SekiroLike.Environment
{
    // TorchLightFlicker adds small procedural intensity changes to indoor lights.
    [RequireComponent(typeof(Light))]
    public class TorchLightFlicker : MonoBehaviour
    {
        public float baseIntensity = 2f;
        public float flickerAmount = 0.35f;
        public float flickerSpeed = 9f;

        Light torchLight;
        float noiseSeed;

        void Awake()
        {
            // Awake caches the Light component and gives each torch a different noise phase.
            torchLight = GetComponent<Light>();
            noiseSeed = Random.value * 100f;
            baseIntensity = torchLight != null ? torchLight.intensity : baseIntensity;
        }

        void Update()
        {
            // Update samples Perlin noise so the light changes smoothly instead of strobing.
            if (torchLight == null)
            {
                return;
            }

            float noise = Mathf.PerlinNoise(noiseSeed, Time.time * flickerSpeed);
            torchLight.intensity = baseIntensity + (noise - 0.5f) * flickerAmount;
        }
    }
}
