using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // DefenseTower scans without allocations and fires pooled projectile prefabs using its current building level stats.
    public class DefenseTower : MonoBehaviour
    {
        public BuildingController building;
        public Team ownerTeam = Team.Player;
        public Transform muzzle;
        public PrefabPool projectilePool;
        [Min(1f)] public float projectileSpeed = 20f;
        [Min(0.05f)] public float scanInterval = 0.2f;

        readonly ColliderQuery targets = new ColliderQuery();
        Combatant currentTarget;
        float nextScanTime;
        float nextShotTime;

        public float CurrentRange => building != null && building.CurrentStats != null ? building.CurrentStats.towerRange : 0f;
        public Combatant CurrentTarget => currentTarget;

        void Awake()
        {
            if (building == null)
            {
                building = GetComponent<BuildingController>();
            }

            if (building != null)
            {
                ownerTeam = building.ownerTeam;
            }
        }

        void Update()
        {
            if (building != null)
            {
                ownerTeam = building.ownerTeam;
                if (!building.IsAlive)
                {
                    return;
                }
            }

            BuildingLevelDefinition stats = building != null ? building.CurrentStats : null;
            if (stats == null || (building != null && building.IsUpgrading) || stats.towerDamage <= 0f || stats.towerRange <= 0f)
            {
                return;
            }

            if (Time.time >= nextScanTime)
            {
                nextScanTime = Time.time + scanInterval;
                currentTarget = FindClosestTarget(stats.towerRange);
            }

            if (currentTarget == null || !currentTarget.isActiveAndEnabled || currentTarget.IsDead || Time.time < nextShotTime)
            {
                return;
            }

            if ((currentTarget.transform.position - transform.position).sqrMagnitude > stats.towerRange * stats.towerRange)
            {
                currentTarget = null;
                return;
            }

            nextShotTime = Time.time + stats.towerCooldown;
            Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up * 4.5f;
            GameObject projectileObject = projectilePool != null ? projectilePool.Rent(origin, Quaternion.identity) : null;
            if (projectileObject != null)
            {
                projectileObject.layer = gameObject.layer;
                Combatant attacker = building != null ? building.Combatant : null;
                projectileObject.GetComponent<DefenseProjectile>()?.Launch(
                    currentTarget, ownerTeam, stats.towerDamage, projectileSpeed, projectilePool, attacker, 1.1f);
            }
        }

        Combatant FindClosestTarget(float range)
        {
            Vector3 origin = transform.position;
            Combatant best = null;
            float maxRangeSqr = range * range;
            float bestScore = float.MaxValue;
            foreach (var hit in targets.Sphere(origin, range, ~0))
            {
                Combatant candidate = hit.GetComponentInParent<Combatant>();
                if (candidate == null || candidate.IsDead || candidate.team == ownerTeam || candidate.team == Team.Neutral)
                {
                    continue;
                }

                float sqrDistance = (candidate.transform.position - origin).sqrMagnitude;
                if (sqrDistance > maxRangeSqr)
                {
                    continue;
                }

                // Towers prioritize mobile units before enemy structures.
                bool isBuilding = candidate.GetComponent<BuildingController>() != null;
                float score = sqrDistance + (isBuilding ? 400f : 0f);
                if (score < bestScore)
                {
                    best = candidate;
                    bestScore = score;
                }
            }

            return best;
        }

        void OnDrawGizmosSelected()
        {
            BuildingLevelDefinition stats = building != null ? building.CurrentStats : null;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, stats != null ? stats.towerRange : 8f);
        }
    }
}
