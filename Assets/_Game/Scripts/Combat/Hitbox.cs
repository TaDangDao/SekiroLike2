using System.Collections;
using System.Collections.Generic;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Combat
{
    // Hitbox is enabled only during active attack frames and sends DamageData to Hurtbox targets.
    [RequireComponent(typeof(Collider))]
    public class Hitbox : MonoBehaviour
    {
        public Combatant owner;
        public float healthDamage = 12f;
        public float postureDamage = 18f;
        public float staggerDuration = 0.7f;
        public bool canBeParried = true;
        public bool isPierceAttack;

        Collider hitCollider;
        readonly HashSet<Hurtbox> touched = new HashSet<Hurtbox>();
        Coroutine activeRoutine;

        void Awake()
        {
            // Awake prepares the collider as an off-by-default trigger so attacks only hit during active frames.
            hitCollider = GetComponent<Collider>();
            hitCollider.isTrigger = true;
            hitCollider.enabled = false;
        }

        public void SetDamage(float health, float posture, float stagger, bool parryable, bool pierceAttack = false)
        {
            // health/posture/stagger/parryable/pierceAttack configure the next active attack window without reallocating hitboxes.
            healthDamage = health;
            postureDamage = posture;
            staggerDuration = stagger;
            canBeParried = parryable;
            isPierceAttack = pierceAttack;
        }

        public void EnableFor(float seconds)
        {
            // seconds is the active-frame duration; restarting the coroutine refreshes the current attack window.
            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
            }

            activeRoutine = StartCoroutine(ActiveWindow(seconds));
        }

        void OnTriggerEnter(Collider other)
        {
            // other is the collider entering this active hitbox; disabled hitboxes ignore all contacts.
            if (!hitCollider.enabled)
            {
                return;
            }

            Hurtbox hurtbox = other.GetComponentInParent<Hurtbox>();
            if (hurtbox == null || touched.Contains(hurtbox) || hurtbox.owner == owner)
            {
                return;
            }

            Vector3 direction = (hurtbox.transform.position - transform.position).normalized;
            // ClosestPoint gives a stable impact point on the touched collider for effects and hit direction logic.
            DamageData data = new DamageData(healthDamage, postureDamage, staggerDuration, canBeParried, owner, direction, other.ClosestPoint(transform.position), false, isPierceAttack);
            HitResult result = hurtbox.ApplyDamage(data);

            if (result != HitResult.None)
            {
                touched.Add(hurtbox);
                // VFX is selected from the final combat result, so a parry never looks like a normal damage hit.
                CombatVfxService.Play(result, data.hitPoint, -direction);
            }
        }

        IEnumerator ActiveWindow(float seconds)
        {
            // The touched set prevents one swing from damaging the same Hurtbox multiple times.
            touched.Clear();
            hitCollider.enabled = true;
            yield return new WaitForSeconds(seconds);
            hitCollider.enabled = false;
            touched.Clear();
        }
    }
}
