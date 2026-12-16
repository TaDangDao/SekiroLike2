using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Combat
{
    // Targetable exposes a lock-on point and availability check for enemies.
    public class Targetable : MonoBehaviour
    {
        public Transform lockPoint;
        public Combatant combatant;

        public Transform LockPoint => lockPoint != null ? lockPoint : transform;
        public bool IsAvailable => combatant == null || !combatant.IsDead;

        void Reset()
        {
            // Reset assigns sensible editor defaults when the component is first added.
            lockPoint = transform;
            combatant = GetComponentInParent<Combatant>();
        }

        void Awake()
        {
            // Awake repairs missing combatant references so lock-on availability can be checked at runtime.
            if (combatant == null)
            {
                combatant = GetComponentInParent<Combatant>();
            }
        }
    }
}
