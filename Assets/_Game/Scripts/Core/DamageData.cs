using UnityEngine;

namespace SekiroLike.Core
{
    // DamageData is passed through hitboxes so receivers can decide how to block, parry, or take damage.
    [System.Serializable]
    public struct DamageData
    {
        public float healthDamage;
        public float postureDamage;
        public float staggerDuration;
        public bool canBeParried;
        public bool bypassGuard;
        public bool isPierceAttack;
        public Combatant owner;
        public Vector3 direction;
        public Vector3 hitPoint;

        /// <summary>
        /// Builds a complete hit payload for a hitbox contact.
        /// healthDamage lowers HealthComponent, postureDamage raises PostureComponent, staggerDuration controls hit stun,
        /// canBeParried lets defenders use parry/deflect logic, owner prevents self hits, direction drives guard angle checks,
        /// hitPoint records where the collider contact happened, bypassGuard skips block/parry rules for special attacks,
        /// and isPierceAttack marks thrusts that can be countered by the player's forward jump counter.
        /// </summary>
        public DamageData(float healthDamage, float postureDamage, float staggerDuration, bool canBeParried, Combatant owner, Vector3 direction, Vector3 hitPoint, bool bypassGuard = false, bool isPierceAttack = false)
        {
            // DamageData stays immutable after construction so hit receivers can make deterministic guard decisions.
            this.healthDamage = healthDamage;
            this.postureDamage = postureDamage;
            this.staggerDuration = staggerDuration;
            this.canBeParried = canBeParried;
            this.bypassGuard = bypassGuard;
            this.isPierceAttack = isPierceAttack;
            this.owner = owner;
            this.direction = direction;
            this.hitPoint = hitPoint;
        }
    }
}
