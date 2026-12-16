using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Combat
{
    // CombatVfxService maps combat outcomes to pooled particle prefabs from one scene-level service.
    public class CombatVfxService : MonoBehaviour
    {
        public PrefabPool hitPool;
        public PrefabPool blockedPool;
        public PrefabPool deflectPool;
        public PrefabPool parryPool;
        public PrefabPool killPool;

        public static CombatVfxService Instance { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                enabled = false;
                return;
            }

            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Plays the particle prefab associated with a resolved hit result at the contact point.
        /// </summary>
        public static void Play(HitResult result, Vector3 point, Vector3 surfaceDirection)
        {
            if (Instance == null)
            {
                return;
            }

            Instance.PlayInternal(result, point, surfaceDirection);
        }

        void PlayInternal(HitResult result, Vector3 point, Vector3 surfaceDirection)
        {
            PrefabPool pool = GetPool(result);
            if (pool == null)
            {
                return;
            }

            Vector3 forward = surfaceDirection.sqrMagnitude > 0.001f ? surfaceDirection.normalized : Vector3.up;
            // FromToRotation remains stable for vertical impacts where LookRotation's forward/up axes become collinear.
            pool.Rent(point, Quaternion.FromToRotation(Vector3.forward, forward));
        }

        PrefabPool GetPool(HitResult result)
        {
            switch (result)
            {
                case HitResult.Blocked:
                    return blockedPool;
                case HitResult.Deflected:
                    return deflectPool;
                case HitResult.Parried:
                    return parryPool;
                case HitResult.Killed:
                    return killPool != null ? killPool : hitPool;
                case HitResult.Hit:
                    return hitPool;
                default:
                    return null;
            }
        }
    }

}
