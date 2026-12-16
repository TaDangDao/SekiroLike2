using System;
using UnityEngine;

namespace SekiroLike.Strategy
{
    public enum ResourceKind
    {
        Gold,
        Wood,
        Food,
        Stone
    }

    public enum BuildingKind
    {
        TownHall,
        Barracks,
        Farm,
        LumberMill,
        Quarry,
        GuardTower,
        Wall
    }

    public enum UnitRole
    {
        Infantry,
        Spearman,
        Archer
    }

    public enum UnitOrderMode
    {
        Idle,
        Move,
        AttackMove,
        AttackTarget,
        Patrol,
        Hold,
        Retreat
    }

    public enum UnitStance
    {
        Aggressive,
        Defensive,
        StandGround
    }

    public enum StrategyTechKind
    {
        WeaponForging,
        IronArmor,
        RapidTraining
    }

    [Serializable]
    public struct ResourceAmount
    {
        public ResourceKind kind;
        [Min(0)] public int amount;

        public ResourceAmount(ResourceKind kind, int amount)
        {
            this.kind = kind;
            this.amount = Mathf.Max(0, amount);
        }
    }

    [Serializable]
    public class BuildingLevelDefinition
    {
        public string displayName = "Level 1";
        public ResourceAmount[] upgradeCost = Array.Empty<ResourceAmount>();
        [Min(0f)] public float upgradeDuration;
        [Min(1f)] public float maxHealth = 250f;
        public ResourceAmount[] productionPerMinute = Array.Empty<ResourceAmount>();
        [Min(0.1f)] public float trainingSpeedMultiplier = 1f;
        [Min(0f)] public float towerDamage;
        [Min(0f)] public float towerRange;
        [Min(0.05f)] public float towerCooldown = 1f;
        [Min(0)] public int populationBonus;
    }

    internal sealed class StrategyTechState
    {
        public const int MaxLevel = 3;
        readonly int[] levels = new int[3];
        public StrategyTechKind? ActiveResearch { get; private set; }
        public float Progress { get; private set; }
        float researchDuration;

        public int GetLevel(StrategyTechKind kind) => levels[(int)kind];
        public void SetLevel(StrategyTechKind kind, int level) => levels[(int)kind] = Mathf.Clamp(level, 0, MaxLevel);
        public bool IsMaxed(StrategyTechKind kind) => levels[(int)kind] >= MaxLevel;
        public float DamageMultiplier => 1f + levels[(int)StrategyTechKind.WeaponForging] * 0.18f;
        public float HealthMultiplier => 1f + levels[(int)StrategyTechKind.IronArmor] * 0.22f;
        public float TrainingSpeedMultiplier => 1f + levels[(int)StrategyTechKind.RapidTraining] * 0.2f;

        public static string NameOf(StrategyTechKind kind)
        {
            switch (kind)
            {
                case StrategyTechKind.WeaponForging: return "Rèn binh khí";
                case StrategyTechKind.IronArmor: return "Giáp sắt";
                case StrategyTechKind.RapidTraining: return "Thao luyện";
                default: return kind.ToString();
            }
        }

        public static string SummaryOf(StrategyTechKind kind)
        {
            switch (kind)
            {
                case StrategyTechKind.WeaponForging: return "+18% Sát thương";
                case StrategyTechKind.IronArmor: return "+22% Sinh lực";
                case StrategyTechKind.RapidTraining: return "+20% Tốc độ tuyển";
                default: return string.Empty;
            }
        }

        readonly ResourceAmount[][] prices = new ResourceAmount[3 * (MaxLevel + 1)][];
        public ResourceAmount[] CostForNext(StrategyTechKind kind)
        {
            int index = (int)kind * (MaxLevel + 1) + GetLevel(kind);
            return prices[index] ??= CalculateCost(kind, GetLevel(kind) + 1);
        }

        static ResourceAmount[] CalculateCost(StrategyTechKind kind, int next)
        {
            switch (kind)
            {
                case StrategyTechKind.WeaponForging:
                    return new[]
                    {
                        new ResourceAmount(ResourceKind.Gold, 110 * next),
                        new ResourceAmount(ResourceKind.Stone, 70 * next)
                    };
                case StrategyTechKind.IronArmor:
                    return new[]
                    {
                        new ResourceAmount(ResourceKind.Gold, 100 * next),
                        new ResourceAmount(ResourceKind.Wood, 80 * next),
                        new ResourceAmount(ResourceKind.Stone, 60 * next)
                    };
                default:
                    return new[]
                    {
                        new ResourceAmount(ResourceKind.Gold, 95 * next),
                        new ResourceAmount(ResourceKind.Food, 95 * next)
                    };
            }
        }

        public bool TryStart(StrategyTechKind kind, ResourceWallet wallet)
        {
            if (ActiveResearch.HasValue || IsMaxed(kind) || wallet == null)
            {
                return false;
            }

            if (!wallet.TrySpend(CostForNext(kind)))
            {
                return false;
            }

            RestoreResearch(kind, 0);
            return true;
        }

        public void RestoreResearch(StrategyTechKind kind, float progress)
        {
            if (IsMaxed(kind)) return;
            ActiveResearch = kind;
            Progress = Mathf.Clamp01(progress);
            researchDuration = 6f + levels[(int)kind] * 3f;
        }

        public bool Tick(float deltaTime, out StrategyTechKind completed)
        {
            completed = default;
            if (!ActiveResearch.HasValue)
            {
                return false;
            }

            Progress = Mathf.Clamp01(Progress + deltaTime / Mathf.Max(1f, researchDuration));
            if (Progress < 1f)
            {
                return false;
            }

            completed = ActiveResearch.Value;
            levels[(int)completed] = Mathf.Min(MaxLevel, levels[(int)completed] + 1);
            ActiveResearch = null;
            Progress = 0f;
            return true;
        }

        public void Reset()
        {
            Array.Clear(levels, 0, levels.Length);
            ActiveResearch = null;
            Progress = 0f;
        }
    }
}
