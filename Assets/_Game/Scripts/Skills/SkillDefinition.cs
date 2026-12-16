using System;
using SekiroLike.Weapons;
using UnityEngine;

namespace SekiroLike.Skills
{
    // SkillDefinition stores one combat art's unlock cost, animation state, timing, and damage profile.
    [Serializable]
    public class SkillDefinition
    {
        public CombatSkillId id = CombatSkillId.WhirlwindSlash;
        public string displayName = "Whirlwind Slash";
        [TextArea(2, 4)] public string description = "A spinning slash that hits nearby enemies twice.";
        public int skillPointCost = 1;
        public CombatSkillId prerequisite;
        public bool hasPrerequisite;
        public WeaponCategory allowedWeapons = WeaponCategory.Any;
        public string animationState = "SkillWhirlwind";
        public int fallbackAttackIndex = 3;
        public float windupTime = 0.18f;
        public float activeTime = 0.16f;
        public float recoveryTime = 0.45f;
        public int hitCount = 2;
        public float hitInterval = 0.12f;
        public float healthDamageMultiplier = 1.1f;
        public float postureDamageMultiplier = 1.35f;
        public float staggerMultiplier = 1f;
        public float cooldown = 0.65f;

        public float TotalDuration
        {
            get
            {
                // TotalDuration covers windup, all active hit windows, intervals between hits, and recovery.
                int safeHits = Mathf.Max(1, hitCount);
                return windupTime + recoveryTime + safeHits * activeTime + Mathf.Max(0, safeHits - 1) * hitInterval;
            }
        }
    }
}
