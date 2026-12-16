using System;
using System.Collections.Generic;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Strategy
{
    public partial class StrategyCommandUI
    {
        [Serializable]
        sealed class Structure
        {
            public BuildingKind kind;
            public int originalIndex;
            public Vector2Int anchor;
            public int level;
            public float upgrade;
            public float healthRatio = 1f;
            public int[] paid;
            public float training;
        }

        [Serializable]
        struct Soldier
        {
            public Vector3 position;
            public float vitality;
            public int unitIndex;
        }

        [Serializable]
        sealed class Battlefield
        {
            public List<Structure> structures = new List<Structure>();
            public List<Soldier> troops = new List<Soldier>();
            public List<float> outposts = new List<float>();
            public int research;
            public float researchProgress;
            public int[] techLevels = new int[3];
        }

        public void SaveBattlefield(string key)
        {
            // Saving on the map must not replace the last snapshot with an inactive army.
            if (!started || !visible) return;
            var data = new Battlefield
            {
                research = tech.ActiveResearch.HasValue ? (int)tech.ActiveResearch.Value + 1 : 0,
                researchProgress = tech.Progress
            };
            for (int i = 0; i < data.techLevels.Length; i++)
            {
                data.techLevels[i] = tech.GetLevel((StrategyTechKind)i);
            }

            foreach (var building in buildings)
            {
                if (building == null || !building.IsAlive) continue;
                var trainer = building.GetComponent<BarracksTrainer>();
                data.structures.Add(new Structure
                {
                    kind = building.definition.kind,
                    originalIndex = Array.IndexOf(flow.buildings, building),
                    anchor = building.PlacedAt ?? Vector2Int.zero,
                    level = building.currentLevel,
                    upgrade = building.IsUpgrading ? building.UpgradeProgress : -1,
                    healthRatio = building.HealthNormalized,
                    paid = trainer != null ? trainer.Pending : null,
                    training = trainer != null ? trainer.TrainingProgress : 0
                });
            }

            foreach (var unit in deployment.Units)
            {
                if (unit == null || !unit.Alive) continue;
                int unitIndex = 0;
                if (barracks != null && barracks.Length > 0 && barracks[0].units != null && unit.Definition != null)
                {
                    int found = Array.IndexOf(barracks[0].units, unit.Definition);
                    if (found >= 0) unitIndex = found;
                }

                data.troops.Add(new Soldier
                {
                    position = unit.transform.position,
                    vitality = unit.Vitality,
                    unitIndex = unitIndex
                });
            }

            foreach (var post in objectives.Posts) data.outposts.Add(post.progress);
            PlayerPrefs.SetInt(key + ".count", data.troops.Count);
            PlayerPrefs.SetString(key, JsonUtility.ToJson(data));
        }

        bool RestoreBattlefield(string key)
        {
            if (!PlayerPrefs.HasKey(key)) return false;
            var data = JsonUtility.FromJson<Battlefield>(PlayerPrefs.GetString(key));
            if (data == null || data.structures == null) return false;

            if (data.techLevels != null)
            {
                for (int i = 0; i < data.techLevels.Length && i < 3; i++)
                {
                    tech.SetLevel((StrategyTechKind)i, data.techLevels[i]);
                }
            }

            if (data.research >= 1 && data.research <= 3)
                tech.RestoreResearch((StrategyTechKind)(data.research - 1), data.researchProgress);
            foreach (var entry in data.structures)
            {
                if (entry.originalIndex >= flow.buildings.Length) continue;
                var building = entry.originalIndex >= 0 ? flow.buildings[entry.originalIndex]
                    : placement.Restore(entry.kind, entry.anchor);
                if (building == null) continue;
                building.SetLevel(entry.level, true);
                building.RestoreUpgrade(entry.upgrade);
                if (entry.healthRatio > 0f && entry.healthRatio < 0.999f && building.Health != null)
                {
                    building.Health.TakeDamage(building.Health.maxHealth * (1f - entry.healthRatio));
                }

                var trainer = building.GetComponent<BarracksTrainer>();
                if (trainer != null)
                {
                    SyncBarracksTech(trainer);
                    trainer.Restore(entry.paid, entry.training);
                }
            }

            for (int i = 0; i < objectives.Posts.Count && i < data.outposts.Count; i++)
                objectives.Posts[i].progress = data.outposts[i];

            foreach (var soldier in data.troops)
            {
                int idx = Mathf.Clamp(soldier.unitIndex, 0, placement.defaultUnitPools.Length - 1);
                var pool = placement.defaultUnitPools[idx];
                var def = placement.defaultUnits != null && idx < placement.defaultUnits.Length ? placement.defaultUnits[idx] : null;
                if (pool == null) continue;

                var obj = pool.Rent(soldier.position, Quaternion.identity);
                if (obj == null) break;
                ArmyDeploymentController.ShowOnBoard(obj, placement.buildingParent);
                var unit = obj.GetComponent<ArmyUnitAI>();
                unit.PrepareForSpawn(Team.Player, pool, null);
                unit.ApplyDefinition(def, tech.DamageMultiplier, tech.HealthMultiplier, placement.projectilePool);
                deployment.Register(unit, soldier.position);
                unit.Stop();
                var health = obj.GetComponent<HealthComponent>();
                if (soldier.vitality < 0.999f)
                    health.TakeDamage(health.maxHealth * (1f - soldier.vitality));
            }

            return true;
        }
    }
}
