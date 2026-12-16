using System;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // UnitDefinition links training cost, combat stats, and role to a prefab pool prepared by the scene builder.
    [CreateAssetMenu(menuName = "SekiroLike/Strategy/Unit Definition", fileName = "UnitDefinition")]
    public class UnitDefinition : ScriptableObject
    {
        public string unitId = "unit";
        public string displayName = "Unit";
        public UnitRole role = UnitRole.Infantry;
        public string shortLabel = "Kiếm";
        public GameObject prefab;
        public ResourceAmount[] trainingCost = Array.Empty<ResourceAmount>();
        [Min(0.1f)] public float trainingDuration = 5f;

        [Header("Combat Stats")]
        [Min(1f)] public float maxHealth = 75f;
        [Min(0.5f)] public float moveSpeed = 3.8f;
        [Min(1f)] public float attackDamage = 11f;
        [Min(0f)] public float postureDamage = 12f;
        [Min(0.5f)] public float attackRange = 1.9f;
        [Min(0.15f)] public float attackCooldown = 1.05f;
        [Min(0.05f)] public float windupTime = 0.25f;
        [Min(1f)] public float detectionRange = 10f;
        [Min(1)] public int populationCost = 1;
        public bool isRanged;
        [Min(1f)] public float projectileSpeed = 20f;
        [Range(0f, 1f)] public float blockChance = 0.2f;
        [Min(0.1f)] public float structureDamageMultiplier = 1f;
        public Color badgeColor = new Color(0.36f, 0.84f, 0.72f, 1f);
    }
}
