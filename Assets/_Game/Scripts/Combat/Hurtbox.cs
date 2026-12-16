using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Combat
{
    // Hurtbox marks a collider that can receive combat damage through its owning Combatant.
    [RequireComponent(typeof(Collider))]
    public class Hurtbox : MonoBehaviour
    {
        public Combatant owner;

        void Reset()
        {
            // Reset runs in the editor when the component is added, wiring the nearest parent Combatant by default.
            owner = GetComponentInParent<Combatant>();
        }

        void Awake()
        {
            // Awake repairs missing inspector references so runtime damage can still resolve.
            if (owner == null)
            {
                owner = GetComponentInParent<Combatant>();
            }
        }

        public HitResult ApplyDamage(DamageData data)
        {
            // data carries health/posture/guard details; the owner decides the final HitResult.
            return owner == null ? HitResult.None : owner.ReceiveHit(data);
        }
    }
}
