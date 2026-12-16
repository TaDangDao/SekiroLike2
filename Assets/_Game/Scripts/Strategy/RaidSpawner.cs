using System.Collections.Generic;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // RaidSpawner manages Iron Gate's garrison, fortified enemy structures, and escalating raid waves.
    public class RaidSpawner : MonoBehaviour
    {
        internal HexRoute Navigation { get; set; }
        public PrefabPool unitPool;
        public PrefabPool archerPool;
        public PrefabPool projectilePool;
        public UnitDefinition meleeDefinition;
        public UnitDefinition archerDefinition;
        public Transform attackTarget;
        public BuildingController townHall;
        public BuildingController enemyKeep;
        public BuildingController[] enemyStructures;
        [Min(1)] public int unitsPerWave = 3;
        [Min(1f)] public float firstWaveDelay = 24f;
        [Min(3f)] public float waveInterval = 38f;
        [Min(0.1f)] public float spawnInterval = 0.45f;

        readonly List<ArmyUnitAI> enemies = new List<ArmyUnitAI>();
        public IReadOnlyList<ArmyUnitAI> Enemies => enemies;
        public int Wave { get; private set; }
        public float Countdown { get; private set; }
        public int Integrity => townHall != null ? Mathf.RoundToInt(townHall.HealthNormalized * 100f) : fallbackIntegrity;
        public bool StrongholdDestroyed => enemyKeep != null && !enemyKeep.IsAlive;

        internal int archerFrequency = 3;
        public const int WaveLimit = 3;
        public bool FinalWave => Wave >= WaveLimit && remaining == 0;
        public int Attackers { get; private set; }
        public bool Repelled => FinalWave && Attackers == 0;
        int fallbackIntegrity = 100;
        int remaining;

        void Spawn(float offset, bool guard, bool ranged)
        {
            PrefabPool pool = ranged && archerPool != null ? archerPool : unitPool;
            if (pool == null) return;
            var obj = pool.Rent(transform.position + transform.right * offset, transform.rotation);
            if (obj == null) return;
            ArmyDeploymentController.ShowOnBoard(obj, transform.parent);
            var unit = obj.GetComponent<ArmyUnitAI>();
            unit.Navigation = Navigation;
            unit.PrepareForSpawn(Team.Enemy, pool, null);
            UnitDefinition def = ranged ? archerDefinition : meleeDefinition;
            if (def != null)
            {
                unit.ApplyDefinition(def, 1f, 1f, projectilePool);
            }

            if (!guard && attackTarget != null)
            {
                unit.Order(attackTarget.position + new Vector3(offset * 0.6f, 0f, 0f), UnitOrderMode.AttackMove);
            }
            else
            {
                unit.SetStance(UnitStance.Defensive);
            }

            if (!guard) Attackers++;
            enemies.Add(unit);
        }

        void Update()
        {
            Attackers = 0;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var unit = enemies[i];
                if (unit == null || !unit.Alive)
                {
                    enemies.RemoveAt(i);
                    continue;
                }

                if (unit.Stance != UnitStance.Defensive)
                {
                    Attackers++;
                    if (!unit.HasOrder && unit.CurrentTarget == null && townHall != null && townHall.IsAlive)
                        unit.Order(townHall.transform.position, UnitOrderMode.AttackTarget, townHall.Combatant);
                }
                // If town hall is absent, legacy fallback applies on arrival.
                if (townHall == null && unit.HasArrived)
                {
                    fallbackIntegrity = Mathf.Max(0, fallbackIntegrity - 15);
                    unit.ReturnToPool();
                    enemies.RemoveAt(i);
                }
            }

            if (FinalWave || Integrity <= 0 || StrongholdDestroyed) return;
            Countdown -= Time.deltaTime;
            if (Countdown > 0f) return;
            if (remaining == 0)
            {
                Wave++;
                remaining = unitsPerWave + Mathf.Min(4, (Wave - 1) / 2);
            }

            bool spawnRanged = archerPool != null && Wave >= 1 && remaining % archerFrequency == 0;
            Spawn((remaining % 3 - 1) * 2.2f, false, spawnRanged);
            remaining--;
            Countdown = remaining > 0 ? spawnInterval : waveInterval;
        }

        public void TriggerNextWaveEarly()
        {
            if (FinalWave || Integrity <= 0 || StrongholdDestroyed || remaining > 0) return;
            Countdown = 0.05f;
        }

        public void StandDown()
        {
            foreach (var unit in enemies)
            {
                if (unit != null) unit.ReturnToPool();
            }

            enemies.Clear();
            Attackers = 0;
            if (enemyStructures != null)
                foreach (var structure in enemyStructures)
                    if (structure != null) structure.gameObject.SetActive(false);
        }

        public void Regroup()
        {
            StandDown();
            fallbackIntegrity = 100;
            if (townHall != null && !townHall.IsAlive) townHall.ResetStructure();
            if (enemyStructures != null)
            {
                foreach (var structure in enemyStructures)
                {
                    if (structure != null) structure.ResetStructure();
                }
            }

            Wave = remaining = 0;
            Countdown = firstWaveDelay;
            Spawn(-2.6f, true, false);
            Spawn(2.6f, true, false);
            if (archerPool != null) Spawn(0f, true, true);
        }
    }
}
