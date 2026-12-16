using SekiroLike.Core;
using System.Collections.Generic;
using SekiroLike.Combat;
using UnityEngine;

namespace SekiroLike.Player
{
    // LockOnController finds nearby Targetable enemies and exposes the active lock target to movement and camera.
    [RequireComponent(typeof(PlayerInputHandler))]
    public class LockOnController : MonoBehaviour
    {
        readonly ColliderQuery targets = new ColliderQuery();
        public float lockRange = 18f;
        public float maxViewAngle = 95f;
        public LayerMask targetMask = ~0;
        public Transform cameraTransform;
        public Transform CurrentTarget { get; private set; }
        public Targetable CurrentTargetable { get; private set; }

        PlayerInputHandler input;

        void Awake()
        {
            // Awake caches input so lock-on can react to one-frame button presses in Update.
            input = GetComponent<PlayerInputHandler>();
        }

        void Update()
        {
            // Update toggles lock-on, cycles targets, and repairs the current target if it dies or becomes invalid.
            if (input.LockOnPressed)
            {
                if (CurrentTarget == null)
                {
                    LockNearest();
                }
                else
                {
                    ClearTarget();
                }
            }

            if (input.SwitchTargetPressed)
            {
                LockNearest(CurrentTargetable);
            }

            if (CurrentTarget != null && (!CurrentTarget.gameObject.activeInHierarchy ||
                Vector3.Distance(transform.position, CurrentTarget.position) > lockRange * 1.35f))
                ClearTarget();

            if (CurrentTargetable != null && !CurrentTargetable.IsAvailable)
            {
                LockNearest(CurrentTargetable);
            }
        }

        public bool HasTarget => CurrentTarget != null;

        public void LockNearest(Targetable ignored = null)
        {
            // ignored is usually the current target, allowing target switching to skip it.
            Targetable best = FindBestTarget(ignored);
            if (best != null || ignored == null || !ignored.IsAvailable) Focus(best);
        }

        public void Focus(Targetable target)
        {
            CurrentTargetable = target;
            CurrentTarget = target != null ? target.LockPoint : null;
        }

        public void ClearTarget()
        {
            // ClearTarget removes both the transform used by camera/movement and the Targetable metadata.
            CurrentTarget = null;
            CurrentTargetable = null;
        }

        Targetable FindBestTarget(Targetable ignored)
        {
            // ignored is excluded from candidates so target cycling can move to the next valid enemy.
            var hits = targets.Sphere(transform.position, lockRange, targetMask);
            List<Targetable> candidates = new List<Targetable>();

            foreach (Collider hit in hits)
            {
                Targetable targetable = hit.GetComponentInParent<Targetable>();
                if (targetable != null && targetable != ignored && targetable.IsAvailable && !candidates.Contains(targetable))
                {
                    candidates.Add(targetable);
                }
            }

            Targetable best = null;
            float bestScore = float.MaxValue;
            Transform view = GetViewTransform();
            Vector3 forward = view != null ? view.forward : transform.forward;
            Vector3 origin = view != null ? view.position : transform.position;

            foreach (Targetable candidate in candidates)
            {
                Vector3 toTarget = candidate.LockPoint.position - origin;
                float angle = Vector3.Angle(forward, toTarget);
                if (angle > maxViewAngle)
                {
                    continue;
                }

                float playerDistance = Vector3.SqrMagnitude(candidate.LockPoint.position - transform.position);
                // Squared distance avoids a square root, and the angle term favors targets near the camera center.
                float score = playerDistance + angle * 0.45f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        Transform GetViewTransform()
        {
            // GetViewTransform returns the assigned camera, lazily caches Camera.main, then falls back to the player.
            if (cameraTransform != null)
            {
                return cameraTransform;
            }

            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                cameraTransform = mainCamera.transform;
                return cameraTransform;
            }

            return transform;
        }

        void OnDrawGizmosSelected()
        {
            // OnDrawGizmosSelected visualizes the search radius used by FindBestTarget.
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, lockRange);
        }
    }
}
