using SekiroLike.Combat;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // DefenseProjectile is a pooled visual projectile that resolves tower and archer damage on arrival.
    public class DefenseProjectile : MonoBehaviour
    {
        Combatant target;
        Combatant attacker;
        PrefabPool pool;
        Team ownerTeam;
        float damage;
        float postureDamage;
        float speed;
        float arcHeight;
        Vector3 startPoint;
        Vector3 lastTargetPoint;
        float progress;
        float travelDuration;

        public void Launch(Combatant newTarget, Team team, float newDamage, float newSpeed, PrefabPool ownerPool,
            Combatant newAttacker = null, float newArcHeight = 0.9f, float newPostureDamage = -1f)
        {
            target = newTarget;
            attacker = newAttacker;
            ownerTeam = team;
            damage = newDamage;
            postureDamage = newPostureDamage >= 0f ? newPostureDamage : newDamage * 0.5f;
            speed = Mathf.Max(1f, newSpeed);
            pool = ownerPool;
            arcHeight = Mathf.Max(0f, newArcHeight);
            startPoint = transform.position;
            lastTargetPoint = newTarget != null ? newTarget.transform.position + Vector3.up : startPoint + Vector3.forward;
            float distance = Vector3.Distance(startPoint, lastTargetPoint);
            travelDuration = Mathf.Max(0.06f, distance / speed);
            progress = 0f;
        }

        void Update()
        {
            if (target != null && target.isActiveAndEnabled && !target.IsDead && target.team != ownerTeam)
            {
                lastTargetPoint = target.transform.position + Vector3.up * 0.95f;
            }
            else if (target == null || target.team == ownerTeam)
            {
                pool?.Return(gameObject);
                return;
            }

            Vector3 previousPos = transform.position;
            progress = Mathf.Clamp01(progress + Time.deltaTime / travelDuration);
            Vector3 linear = Vector3.Lerp(startPoint, lastTargetPoint, progress);
            float arc = Mathf.Sin(progress * Mathf.PI) * arcHeight;
            Vector3 nextPos = linear + Vector3.up * arc;
            Vector3 delta = nextPos - previousPos;
            if (delta.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            }

            transform.position = nextPos;
            if (progress < 1f)
            {
                return;
            }

            if (target != null && target.isActiveAndEnabled && !target.IsDead && target.team != ownerTeam)
            {
                Vector3 hitDir = (lastTargetPoint - startPoint).normalized;
                DamageData data = new DamageData(damage, postureDamage, 0.2f, false, attacker, hitDir, lastTargetPoint, true);
                HitResult result = target.ReceiveHit(data);
                CombatVfxService.Play(result, lastTargetPoint, -hitDir);
            }

            pool?.Return(gameObject);
        }
    }
}
