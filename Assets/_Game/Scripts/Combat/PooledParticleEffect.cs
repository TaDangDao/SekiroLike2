using System.Collections;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Combat
{
    // PooledParticleEffect restarts every particle system in a prefab and returns it after the longest lifetime.
    public class PooledParticleEffect : MonoBehaviour
    {
        [Min(0.05f)] public float returnDelay = 1.25f;

        ParticleSystem[] particles;
        Coroutine returnRoutine;

        void Awake()
        {
            particles = GetComponentsInChildren<ParticleSystem>(true);
        }

        void OnEnable()
        {
            Restart();
        }

        public void Restart()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (particles == null || particles.Length == 0)
            {
                particles = GetComponentsInChildren<ParticleSystem>(true);
            }

            foreach (ParticleSystem particle in particles)
            {
                particle.Clear(true);
                particle.Play(true);
            }

            if (returnRoutine != null)
            {
                StopCoroutine(returnRoutine);
            }

            returnRoutine = StartCoroutine(ReturnAfterDelay());
        }

        IEnumerator ReturnAfterDelay()
        {
            yield return new WaitForSeconds(returnDelay);
            returnRoutine = null;
            GetComponent<PooledObject>()?.Release();
        }
    }
}
