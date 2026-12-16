using SekiroLike.Player;
using UnityEngine;

namespace SekiroLike.CameraSystem
{
    // ThirdPersonCamera follows the player and pivots toward the lock-on target when one is active.
    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public PlayerInputHandler input;
        public LockOnController lockOn;
        public Vector3 offset = new Vector3(0f, 3.2f, -5.4f);
        public float lookSensitivity = 0.12f;
        public float followSmooth = 12f;
        public float minPitch = -25f;
        public float maxPitch = 68f;

        float yaw;
        float pitch = 8f;
        readonly RaycastHit[] hits = new RaycastHit[20];
        bool snap = true;
        Vector3 courtyardCenter;
        float courtyardRadius;
        float edgeBlend;
        Transform strikeVictim;
        Vector3 strikeStart, strikeSide;
        Quaternion strikeRotation;
        float strikeTime;

        public void BeginBreakShot(Transform victim)
        {
            strikeVictim=victim;
            strikeStart=transform.position;
            strikeRotation=transform.rotation;
            strikeTime=Time.time;
            strikeSide=Vector3.Cross(Vector3.up,(victim.position-target.position).normalized);
            if(Vector3.Dot(strikeSide,courtyardCenter-victim.position)<0) strikeSide=-strikeSide;
        }

        public void EndBreakShot() => strikeVictim=null;

        void FrameBreakStrike()
        {
            float elapsed=Time.time-strikeTime;
            float blend=Mathf.SmoothStep(0,1,elapsed/.27f);
            float arc=Mathf.SmoothStep(0,1,elapsed/1.22f);
            var center=Vector3.Lerp(target.position,strikeVictim.position,.52f);
            var forward=Vector3.ProjectOnPlane(strikeVictim.position-target.position,Vector3.up).normalized;
            var eye=center+strikeSide*(3.12f-.38f*arc)-forward*(1.57f-2.1f*arc);
            var flat=Vector3.ProjectOnPlane(eye-courtyardCenter,Vector3.up);
            eye+=Vector3.ClampMagnitude(flat,courtyardRadius-.35f)-flat;
            eye.y=center.y+Mathf.Lerp(1.94f,1.04f,arc);
            var aim=Quaternion.LookRotation(center+Vector3.up*.94f-eye);
            transform.SetPositionAndRotation(Vector3.Lerp(strikeStart,eye,blend),Quaternion.Slerp(strikeRotation,aim,blend));
        }

        public void SetCourtyard(Vector3 center, float radius)
        {
            courtyardCenter = center;
            courtyardRadius = radius;
        }

        void OnEnable() => snap = true;

        void LateUpdate()
        {
            // LateUpdate runs after player movement so the camera follows the final position for this frame.
            if (target == null)
            {
                return;
            }

            if(strikeVictim) { FrameBreakStrike(); return; }
            Transform lockedTarget = lockOn != null ? lockOn.CurrentTarget : null;
            if (lockedTarget == null && input != null)
            {
                yaw += input.Look.x * lookSensitivity;
                pitch = Mathf.Clamp(pitch - input.Look.y * lookSensitivity, minPitch, maxPitch);
                // Clamp keeps the camera pitch inside a playable vertical range instead of flipping over the player.
            }
            else if (lockedTarget != null)
            {
                Vector3 toTarget = lockedTarget.position - target.position;
                float facing = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
                yaw = snap ? facing : Mathf.LerpAngle(yaw, facing, 1 - Mathf.Exp(-13 * Time.deltaTime));
                // Atan2 converts the horizontal target direction into a yaw angle that faces the lock-on target.
                pitch = Mathf.Lerp(pitch, 6f, Time.deltaTime * 5f);
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desiredPosition = target.position + rotation * offset;
            // Raise the view before a backward dodge would push it through the rail.
            // Keep the camera inside the arena so foreground lanterns cannot hide the next hit.
            float edge = 0;
            if (courtyardRadius > 0 && lockedTarget)
            {
                // Slide off the centreline at close range so the hero's head does not hide the wind-up.
                float separation=Vector3.ProjectOnPlane(lockedTarget.position-target.position,Vector3.up).magnitude;
                desiredPosition+=rotation*Vector3.right*Mathf.SmoothStep(1.55f,0,Mathf.InverseLerp(2,6,separation));
                var radial = Vector3.ProjectOnPlane(desiredPosition - courtyardCenter,Vector3.up);
                float overflow = radial.magnitude - courtyardRadius;
                edge = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-1,4,overflow));
                if (overflow > 0) desiredPosition -= radial.normalized * overflow;
                desiredPosition.y += edge * 2.4f;
            }
            edgeBlend = snap ? edge : Mathf.Lerp(edgeBlend, edge, 1 - Mathf.Exp(-followSmooth * Time.deltaTime));
            // Rotating the offset keeps the camera at the same shoulder distance while orbiting around the target.
            Vector3 pivot = target.position + Vector3.up * 1.45f;
            Vector3 next = snap ? desiredPosition : Vector3.Lerp(transform.position, desiredPosition, 1 - Mathf.Exp(-followSmooth * Time.deltaTime));
            snap = false;
            Vector3 path = next - pivot;
            float distance = path.magnitude;
            int count = Physics.SphereCastNonAlloc(pivot, 0.23f, path.normalized, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.transform.IsChildOf(target) || hit.collider.GetComponentInParent<SekiroLike.Core.Combatant>() != null) continue;
                distance = Mathf.Min(distance, Mathf.Max(0.5f, hit.distance - 0.1f));
            }
            transform.position = pivot + path.normalized * distance;

            Vector3 lookPoint = lockedTarget != null
                ? Vector3.Lerp(target.position + Vector3.up * (1.4f - .6f*edgeBlend), lockedTarget.position, .55f - .22f*edgeBlend)
                : target.position + Vector3.up * 1.45f;
            // The lock-on look point blends between player and enemy so both remain framed.
            transform.rotation = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
        }
    }
}
