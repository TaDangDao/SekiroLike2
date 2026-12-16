using UnityEngine;

namespace SekiroLike.Combat
{
    // GrapplePoint marks a hook target and can resolve a nearby landing surface for ledge-style traversal.
    public class GrapplePoint : MonoBehaviour
    {
        public float snapRadius = 1.1f;
        public bool autoMantleToNearbyGround = true;
        public Transform landingTarget;
        public LayerMask landingMask = ~0;
        public float landingSearchRadius = 3.5f;
        public float landingProbeHeight = 4f;
        public float landingProbeDepth = 8f;
        public float minLandingNormalY = 0.65f;
        public float landingFootOffset = 0.05f;
        public float mantleTriggerDistance = 1.6f;
        public float mantleDuration = 0.28f;
        public float mantleArcHeight = 1.35f;

        public bool TryGetLandingPosition(Transform traveler, out Vector3 landingPosition)
        {
            // traveler is the grappling actor; landingPosition returns the best safe surface near this hook point.
            // Explicit landing targets are useful for hand-authored ledges or awkward geometry.
            if (landingTarget != null)
            {
                landingPosition = landingTarget.position;
                return true;
            }

            if (!autoMantleToNearbyGround)
            {
                landingPosition = Vector3.zero;
                return false;
            }

            // Nearby solid colliders are searched so a grapple near a platform can finish on top of that platform.
            Collider[] colliders = Physics.OverlapSphere(transform.position, landingSearchRadius, landingMask, QueryTriggerInteraction.Ignore);
            bool found = false;
            float bestScore = float.MaxValue;
            landingPosition = Vector3.zero;

            foreach (Collider candidate in colliders)
            {
                if (!IsValidLandingCollider(candidate, traveler))
                {
                    continue;
                }

                if (!TryFindSurface(candidate, out Vector3 surfacePoint))
                {
                    continue;
                }

                float horizontalDistance = Vector2.Distance(new Vector2(surfacePoint.x, surfacePoint.z), new Vector2(transform.position.x, transform.position.z));
                if (horizontalDistance > landingSearchRadius)
                {
                    continue;
                }

                // The score favors nearby surfaces and slightly penalizes large height differences from the hook.
                float score = Vector3.Distance(transform.position, surfacePoint) + Mathf.Abs(surfacePoint.y - transform.position.y) * 0.25f;
                if (score < bestScore)
                {
                    bestScore = score;
                    landingPosition = surfacePoint + Vector3.up * landingFootOffset;
                    found = true;
                }
            }

            return found;
        }

        bool IsValidLandingCollider(Collider candidate, Transform traveler)
        {
            // candidate is a nearby collider; traveler is optional and prevents selecting the player's own colliders.
            // Trigger volumes, actors, the grappling marker itself, and the traveler should never become ledge targets.
            if (candidate == null || candidate.isTrigger || candidate is CharacterController)
            {
                return false;
            }

            if (traveler != null && candidate.transform.IsChildOf(traveler))
            {
                return false;
            }

            GrapplePoint point = candidate.GetComponentInParent<GrapplePoint>();
            return point == null || point != this;
        }

        bool TryFindSurface(Collider candidate, out Vector3 surfacePoint)
        {
            // candidate is probed from above; surfacePoint returns the highest walkable hit found on that collider.
            // Several ray origins are tested because the closest point may be on a wall face instead of the top surface.
            Bounds bounds = candidate.bounds;
            Vector3 closest = candidate.ClosestPoint(transform.position);
            Vector3[] samples =
            {
                closest,
                new Vector3(closest.x, bounds.max.y, closest.z),
                new Vector3(bounds.center.x, bounds.max.y, bounds.center.z),
                new Vector3(transform.position.x, bounds.max.y, transform.position.z)
            };

            bool found = false;
            float bestScore = float.MaxValue;
            surfacePoint = Vector3.zero;

            foreach (Vector3 sample in samples)
            {
                Vector3 origin = new Vector3(sample.x, bounds.max.y + landingProbeHeight, sample.z);
                float rayLength = landingProbeHeight + landingProbeDepth;
                // Raycasting downward from above finds top faces and rejects side faces through the normal check below.
                if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayLength, landingMask, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                if (hit.normal.y < minLandingNormalY || !IsValidLandingCollider(hit.collider, null))
                {
                    continue;
                }

                float score = Vector3.Distance(transform.position, hit.point);
                if (score < bestScore)
                {
                    bestScore = score;
                    surfacePoint = hit.point;
                    found = true;
                }
            }

            return found;
        }

        void OnDrawGizmos()
        {
            // OnDrawGizmos has no gameplay effect; it visualizes hook and mantle search distances in the Scene view.
            // The gizmo shows both the hook radius and the nearby surface search radius for level layout.
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, snapRadius);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.down * 1.5f);

            Gizmos.color = new Color(0.2f, 1f, 0.45f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, landingSearchRadius);

            if (landingTarget != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(transform.position, landingTarget.position);
                Gizmos.DrawWireSphere(landingTarget.position, 0.25f);
            }
        }
    }
}
