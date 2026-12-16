using UnityEngine;
using SekiroLike.CameraSystem;

namespace SekiroLike.Campaign
{
    // Camera paths are relative to the two actors, including finishes near the arena wall.
    internal sealed class DuelCamera
    {
        readonly Camera view;
        readonly ThirdPersonCamera follow;
        readonly bool wasFollowing;
        readonly float fov;
        readonly Transform hero, boss;
        readonly Vector3 center;
        readonly float bossHeight;
        readonly SekiroLike.Player.LockOnController lockOn;
        Vector3 side, winnerPosition, direction;
        float winnerHeight;
        Vector3 lastPosition;
        Quaternion lastRotation;
        float lastFov;

        public DuelCamera(Camera view, Transform hero, Transform boss)
        {
            this.view = view;
            this.hero = hero;
            this.boss = boss;
            follow = view.GetComponent<ThirdPersonCamera>();
            wasFollowing = follow && follow.enabled;
            fov = view.fieldOfView;
            center = (hero.position + boss.position) * .5f;
            lockOn = hero.GetComponent<SekiroLike.Player.LockOnController>();
            bossHeight = boss.GetComponent<CharacterController>().height;
        }

        public void Begin()
        {
            if (follow) follow.enabled = false;
            Opening(0);
        }

        public void Finish(Transform winner, Transform loser)
        {
            if (follow) follow.enabled = false;
            lastPosition = view.transform.position;
            lastRotation = view.transform.rotation;
            lastFov = view.fieldOfView;
            winnerPosition = winner.position;
            winnerHeight = winner.GetComponent<CharacterController>().height;
            direction = Vector3.ProjectOnPlane(loser.position - winnerPosition, Vector3.up).normalized;
            if (direction.sqrMagnitude < .01f) direction = winner.forward;
            side = Vector3.Cross(Vector3.up, direction);
            // Orbit from the side with more space, away from the outer railing.
            if (Vector3.Dot(side, center-winnerPosition) < 0) side = -side;
        }

        public void Restore()
        {
            if (view) view.fieldOfView = fov;
            if (follow) follow.enabled = wasFollowing;
        }

        void Shot(Vector3 position, Vector3 aim, float angle, float offset = 0)
        {
            Vector3 forward = aim - position;
            var rotation = Quaternion.LookRotation(forward, Vector3.up);
            // Place the actor to the right of the title, independent of aspect ratio.
            float yaw = Mathf.Atan(offset * Mathf.Tan(angle * Mathf.Deg2Rad * .5f) * view.aspect) * Mathf.Rad2Deg;
            view.transform.SetPositionAndRotation(position, rotation * Quaternion.Euler(0,-yaw,0));
            view.fieldOfView = angle;
        }

        public void Opening(float t)
        {
            if (t < .30f)
            {
                float u = t / .30f;
                var arm = Quaternion.Euler(0, Mathf.Lerp(-29,-5,u),0) * Vector3.right;
                Shot(center + arm * (12.5f - 1.9f*u) + Vector3.up * (6.4f - 4*u),
                    center + Vector3.up, 49);
            }
            else if (t < .79f)
            {
                float u = (t-.30f)/.49f;
                var arm = Quaternion.Euler(0,Mathf.Lerp(-28,4,u),0) * boss.forward;
                Shot(boss.position + (arm * (1.68f-.26f*u) + Vector3.up * .47f)*bossHeight,
                    boss.position + Vector3.up * (bossHeight * .425f), 43, .36f);
            }
            else
            {
                float u = Mathf.SmoothStep(0,1,(t-.79f)/.21f);
                Vector3 shoulder = hero.position + new Vector3(1.3f,1.2f,-2.4f);
                var target = lockOn ? lockOn.CurrentTarget : null;
                var aim = Vector3.Lerp(hero.position + Vector3.up*1.4f, target ? target.position : boss.position, .55f);
                var end = hero.position + Quaternion.Euler(6,0,0) * (follow ? follow.offset : new Vector3(0,3,-5));
                Shot(Vector3.Lerp(shoulder,end,u), aim, Mathf.Lerp(49,fov,u));
            }
        }

        public void Closing(float t)
        {
            if (t < .29f)
            {
                // Hold the actual impact in frame while the fallen actor finishes their animation.
                float u = t/.29f;
                view.transform.SetPositionAndRotation(lastPosition + lastRotation*Vector3.forward*(u*.55f), lastRotation);
                view.fieldOfView = Mathf.Lerp(lastFov, lastFov-5,u);
                return;
            }
            float p = (t-.29f)/.71f;
            Vector3 arm = Vector3.Slerp(side, direction, .48f + .36f*p);
            Vector3 camera = winnerPosition + (arm * (1.88f+.4f*p) + Vector3.up * (.39f+.23f*p))*winnerHeight;
            Vector3 flat = Vector3.ProjectOnPlane(camera-center,Vector3.up);
            camera += Vector3.ClampMagnitude(flat,13.1f) - flat;
            Shot(camera, winnerPosition + Vector3.up * (.46f*winnerHeight), 46, .36f);
        }
    }
}
