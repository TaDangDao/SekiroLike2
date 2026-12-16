using System;
using System.Collections.Generic;
using SekiroLike.Weapons;
using UnityEngine;

namespace SekiroLike.Skills
{
    // PlayerSkillTree tracks Sekiro-like combat art unlocks, skill points, and the equipped combat art.
    public class PlayerSkillTree : MonoBehaviour
    {
        public int skillPoints = 2;
        public List<SkillDefinition> skills = new List<SkillDefinition>();
        public CombatSkillId equippedSkill = CombatSkillId.WhirlwindSlash;

        readonly HashSet<CombatSkillId> unlocked = new HashSet<CombatSkillId>();

        public event Action OnSkillTreeChanged;
        public IReadOnlyCollection<CombatSkillId> UnlockedSkills => unlocked;

        void Awake()
        {
            // Awake ensures old scenes have a complete default skill tree without requiring ScriptableObjects.
            EnsureDefaultSkills();
            UnlockFreeRootSkills();
        }

        void EnsureDefaultSkills()
        {
            // EnsureDefaultSkills fills the tree with four iconic combat arts if no custom list was assigned.
            if (skills.Count > 0)
            {
                return;
            }

            skills.Add(new SkillDefinition
            {
                id = CombatSkillId.WhirlwindSlash,
                displayName = "Whirlwind Slash",
                description = "A broad spinning slash that pressures several enemies.",
                skillPointCost = 0,
                allowedWeapons = WeaponCategory.Any,
                animationState = "SkillWhirlwind",
                fallbackAttackIndex = 3,
                windupTime = 0.16f,
                activeTime = 0.12f,
                recoveryTime = 0.38f,
                hitCount = 2,
                hitInterval = 0.12f,
                healthDamageMultiplier = 1.05f,
                postureDamageMultiplier = 1.25f
            });
            skills.Add(new SkillDefinition
            {
                id = CombatSkillId.IchimonjiDouble,
                displayName = "Ichimonji: Double",
                description = "Two heavy overhead cuts that deal high posture damage.",
                skillPointCost = 2,
                prerequisite = CombatSkillId.WhirlwindSlash,
                hasPrerequisite = true,
                allowedWeapons = WeaponCategory.Any,
                animationState = "SkillIchimonjiDouble",
                fallbackAttackIndex = 4,
                windupTime = 0.32f,
                activeTime = 0.13f,
                recoveryTime = 0.55f,
                hitCount = 2,
                hitInterval = 0.22f,
                healthDamageMultiplier = 1.2f,
                postureDamageMultiplier = 1.9f,
                staggerMultiplier = 1.2f
            });
            skills.Add(new SkillDefinition
            {
                id = CombatSkillId.AshinaCross,
                displayName = "Ashina Cross",
                description = "A fast two-cut draw technique for punishing openings.",
                skillPointCost = 3,
                prerequisite = CombatSkillId.IchimonjiDouble,
                hasPrerequisite = true,
                allowedWeapons = WeaponCategory.Any,
                animationState = "SkillAshinaCross",
                fallbackAttackIndex = 1,
                windupTime = 0.2f,
                activeTime = 0.1f,
                recoveryTime = 0.46f,
                hitCount = 2,
                hitInterval = 0.08f,
                healthDamageMultiplier = 1.45f,
                postureDamageMultiplier = 1.45f
            });
            skills.Add(new SkillDefinition
            {
                id = CombatSkillId.HighMonk,
                displayName = "High Monk",
                description = "A rising martial combo that punishes sweeps with posture pressure.",
                skillPointCost = 3,
                prerequisite = CombatSkillId.WhirlwindSlash,
                hasPrerequisite = true,
                allowedWeapons = WeaponCategory.Any,
                animationState = "SkillHighMonk",
                fallbackAttackIndex = 3,
                windupTime = 0.12f,
                activeTime = 0.1f,
                recoveryTime = 0.5f,
                hitCount = 3,
                hitInterval = 0.1f,
                healthDamageMultiplier = 0.9f,
                postureDamageMultiplier = 1.7f
            });
        }

        void UnlockFreeRootSkills()
        {
            // UnlockFreeRootSkills grants cost-free root skills so the player always has one combat art to test.
            foreach (SkillDefinition skill in skills)
            {
                if (skill.skillPointCost <= 0)
                {
                    unlocked.Add(skill.id);
                    equippedSkill = skill.id;
                }
            }
        }

        public void AddSkillPoints(int amount)
        {
            // amount is clamped to positive values because pickups should never remove skill points.
            skillPoints += Mathf.Max(1, amount);
            OnSkillTreeChanged?.Invoke();
        }

        public bool IsUnlocked(CombatSkillId id)
        {
            // IsUnlocked is used by combat and UI to check whether a skill can be equipped or executed.
            return unlocked.Contains(id);
        }

        public bool TryUnlock(CombatSkillId id)
        {
            // TryUnlock spends skill points if cost and prerequisite checks pass.
            SkillDefinition skill = GetSkill(id);
            if (!CanUnlock(id))
            {
                return false;
            }

            skillPoints -= skill.skillPointCost;
            unlocked.Add(id);
            equippedSkill = id;
            OnSkillTreeChanged?.Invoke();
            return true;
        }

        public bool CanUnlock(CombatSkillId id)
        {
            // CanUnlock checks cost, duplicate unlocks, and prerequisites without spending any skill points.
            SkillDefinition skill = GetSkill(id);
            if (skill == null || unlocked.Contains(id))
            {
                return false;
            }

            if (skill.hasPrerequisite && !unlocked.Contains(skill.prerequisite))
            {
                return false;
            }

            return skillPoints >= skill.skillPointCost;
        }

        public bool UnlockNextAffordable()
        {
            // UnlockNextAffordable is a prototype shortcut for testing the tree without a final menu.
            foreach (SkillDefinition skill in skills)
            {
                if (TryUnlock(skill.id))
                {
                    return true;
                }
            }

            return false;
        }

        public bool CycleEquippedSkill()
        {
            // CycleEquippedSkill rotates through unlocked skills and equips the next one.
            if (skills.Count == 0 || unlocked.Count == 0)
            {
                return false;
            }

            int startIndex = Mathf.Max(0, skills.FindIndex(skill => skill.id == equippedSkill));
            for (int step = 1; step <= skills.Count; step++)
            {
                SkillDefinition candidate = skills[(startIndex + step) % skills.Count];
                if (unlocked.Contains(candidate.id))
                {
                    equippedSkill = candidate.id;
                    OnSkillTreeChanged?.Invoke();
                    return true;
                }
            }

            return false;
        }

        public SkillDefinition GetEquippedSkill()
        {
            // GetEquippedSkill returns null if the selected skill has not been unlocked yet.
            return unlocked.Contains(equippedSkill) ? GetSkill(equippedSkill) : null;
        }

        public bool TryEquip(CombatSkillId id)
        {
            // TryEquip changes the active combat art only when the skill has already been unlocked.
            if (!unlocked.Contains(id))
            {
                return false;
            }

            equippedSkill = id;
            OnSkillTreeChanged?.Invoke();
            return true;
        }

        public SkillDefinition GetSkill(CombatSkillId id)
        {
            // GetSkill searches by stable enum id instead of display text, which can change for localization.
            return skills.Find(skill => skill.id == id);
        }

        public bool IsSkillAllowedForWeapon(SkillDefinition skill, WeaponCategory currentWeapon)
        {
            // Any works with every weapon; otherwise the skill requires a matching category.
            return skill != null && (skill.allowedWeapons == WeaponCategory.Any || skill.allowedWeapons == currentWeapon);
        }
    }
}
