using System.Collections;
using SekiroLike.Combat;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Player
{
    // GrapplingHookController pulls the player to the nearest GrapplePoint inside the camera's forward cone.
    [RequireComponent(typeof(PlayerInputHandler))]
    [RequireComponent(typeof(PlayerMovement))]
    [RequireComponent(typeof(Combatant))]
    public class GrapplingHookController : MonoBehaviour
    {
        readonly ColliderQuery targets = new ColliderQuery();
        public float detectionRange = 16f;
        public float maxCameraAngle = 38f;
        public Transform cameraTransform;
        public float grappleSpeed = 18f;
        public float arriveDistance = 0.9f;
        public LayerMask grappleMask = ~0;
        public GrapplePoint CurrentCandidate { get; private set; }

        PlayerInputHandler input;
        PlayerMovement movement;
        Combatant combatant;
        Coroutine grappleRoutine;

        void Awake()
        {
            // Awake caches input, movement, and combat state used by candidate selection and traversal.
            input = GetComponent<PlayerInputHandler>();
            movement = GetComponent<PlayerMovement>();
            combatant = GetComponent<Combatant>();
        }

        void Update()
        {
            // Update keeps CurrentCandidate fresh for UI prompts and starts exactly one grapple coroutine at a time.
            // Update refreshes the best hook candidate and starts traversal when the player presses grapple.
            CurrentCandidate = FindBestPoint();

            if (input.GrapplePressed && grappleRoutine == null && !combatant.IsDead && !combatant.IsStaggered)
            {
                GrapplePoint point = CurrentCandidate;
                if (point != null)
                {
                    grappleRoutine = StartCoroutine(GrappleRoutine(point));
                }
            }
        }

        GrapplePoint FindBestPoint()
        {
            // FindBestPoint returns the closest camera-facing hook candidate or null if none passes the angle/range tests.
            // The selected point must be inside the camera cone so grappling follows the player's view intent.
            Transform view = GetViewTransform();
            if (view == null)
            {
                return null;
            }

            var hits = targets.Sphere(transform.position, detectionRange, grappleMask);
            GrapplePoint best = null;
            float bestScore = float.MaxValue;

            foreach (Collider hit in hits)
            {
                GrapplePoint point = hit.GetComponentInParent<GrapplePoint>();
                if (point == null)
                {
                    continue;
                }

                Vector3 cameraToPoint = point.transform.position - view.position;
                float angle = Vector3.Angle(view.forward, cameraToPoint);
                if (angle > maxCameraAngle)
                {
                    continue;
                }

                Vector3 playerToPoint = point.transform.position - transform.position;
                float distance = playerToPoint.magnitude;
                float cameraForwardDistance = Mathf.Max(0f, Vector3.Dot(cameraToPoint, view.forward));
                float score = distance + angle * 0.2f + cameraForwardDistance * 0.05f;
                // The score primarily prefers nearby points, then favors points near the center of the camera view.
                if (score < bestScore)
                {
                    bestScore = score;
                    best = point;
                }
            }

            return best;
        }

        Transform GetViewTransform()
        {
            // GetViewTransform returns the current camera transform used for forward-cone scoring.
            // Camera lookup is cached lazily so scene-generated cameras and manually assigned cameras both work.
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

            return movement.cameraTransform != null ? movement.cameraTransform : transform;
        }

        IEnumerator GrappleRoutine(GrapplePoint point)
        {
            // point is the selected hook target; this routine owns player control until arrival or mantle completes.
            // GrappleRoutine pulls toward the hook, then optionally vaults onto nearby terrain when the hook reaches a ledge.
            combatant.ActionLocked = true;
            movement.SetExternalControl(true);

            Transform pointTransform = point != null ? point.transform : null;
            while (pointTransform != null)
            {
                Vector3 toPoint = pointTransform.position - transform.position;
                float stopDistance = Mathf.Max(arriveDistance, point.mantleTriggerDistance);
                if (toPoint.magnitude <= stopDistance)
                {
                    if (point != null && point.TryGetLandingPosition(transform, out Vector3 landingPosition))
                    {
                        yield return MantleToLanding(landingPosition, point.mantleDuration, point.mantleArcHeight);
                    }

                    break;
                }

                FaceToward(toPoint);

                Vector3 step = toPoint.normalized * grappleSpeed * Time.deltaTime;
                if (step.magnitude > toPoint.magnitude)
                {
                    // Clamp the final step so the player never overshoots past the hook point in one frame.
                    step = toPoint;
                }

                movement.MoveExternal(step);
                yield return null;
            }

            movement.SetExternalControl(false);
            combatant.ActionLocked = false;
            grappleRoutine = null;
        }

        IEnumerator MantleToLanding(Vector3 landingPosition, float duration, float arcHeight)
        {
            // landingPosition is the final ledge point, duration controls travel time, and arcHeight controls the hop curve.
            // MantleToLanding gives the final approach an upward arc so the character climbs onto the nearby platform.
            Vector3 start = transform.position;
            duration = Mathf.Max(0.05f, duration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Vector3 desired = Vector3.Lerp(start, landingPosition, t);
                desired.y += Mathf.Sin(t * Mathf.PI) * arcHeight;
                // Sin(pi * t) creates zero lift at start/end and maximum lift halfway through the mantle.
                movement.MoveExternal(desired - transform.position);
                FaceToward(landingPosition - transform.position);
                yield return null;
            }

            movement.MoveExternal(landingPosition - transform.position);
        }

        void FaceToward(Vector3 direction)
        {
            // direction is flattened to the XZ plane so grappling rotates yaw only, not pitch.
            // Only the horizontal direction is used so the character does not tilt upward while flying.
            Vector3 flatFacing = direction;
            flatFacing.y = 0f;
            if (flatFacing.sqrMagnitude <= 0.01f)
            {
                return;
            }

            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatFacing.normalized, Vector3.up), 18f * Time.deltaTime);
        }

        void OnDrawGizmosSelected()
        {
            // OnDrawGizmosSelected is editor-only visualization for range and camera-forward targeting.
            // Selected gizmos preview the detection sphere and the camera forward direction used for candidate scoring.
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, detectionRange);

            Transform view = cameraTransform != null ? cameraTransform : transform;
            Gizmos.color = Color.blue;
            Gizmos.DrawRay(view.position, view.forward * detectionRange);
        }
    }
}
