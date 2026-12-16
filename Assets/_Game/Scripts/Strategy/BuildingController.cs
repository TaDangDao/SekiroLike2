using System;
using System.Collections.Generic;
using SekiroLike.Combat;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // BuildingController manages level visuals, combat health, repairs, upgrades, and demolition for RTS structures.
    [RequireComponent(typeof(HealthComponent))]
    public class BuildingController : MonoBehaviour
    {
        public static readonly List<BuildingController> ActiveBuildings = new List<BuildingController>();

        public BuildingDefinition definition;
        public ResourceWallet wallet;
        public GameObject[] levelVisuals = Array.Empty<GameObject>();
        [Min(0)] public int currentLevel;
        public Team ownerTeam = Team.Player;
        public bool canBeDemolished = true;
        public float combatRadius = 2.6f;

        public event Action<BuildingController> OnLevelChanged;
        public event Action<BuildingController> OnDestroyed;

        public Vector2Int? PlacedAt { get; internal set; }
        public ResourceAmount[] BuildCost { get; internal set; }
        public List<HexBuildSlot> OccupiedSlots { get; } = new List<HexBuildSlot>(3);

        internal void RestoreUpgrade(float progress)
        {
            IsUpgrading = !IsMaxLevel && progress >= 0;
            UpgradeProgress = IsUpgrading ? Mathf.Clamp01(progress) : 0;
        }

        public bool IsUpgrading { get; private set; }
        public float UpgradeProgress { get; private set; }
        public int LevelNumber => currentLevel + 1;
        public bool IsMaxLevel => definition == null || definition.levels == null || currentLevel >= definition.levels.Length - 1;
        public BuildingLevelDefinition CurrentStats => definition != null ? definition.GetLevel(currentLevel) : null;
        public Combatant Combatant => combatant;
        public HealthComponent Health => health;
        public bool IsAlive => health == null || !health.IsDead;
        public bool IsDamaged => health != null && !health.IsDead && health.CurrentHealth < health.maxHealth - 0.5f;
        public float HealthNormalized => health != null ? health.Normalized : 1f;
        public float LastDamagedTime { get; private set; } = -100f;

        HealthComponent health;
        Combatant combatant;
        float previousHealth = -1f;

        void Awake()
        {
            health = GetComponent<HealthComponent>();
            EnsureCombatComponents();
            foreach (var level in levelVisuals)
            {
                if (level == null) continue;
                level.transform.localPosition += Vector3.up * 0.71f;
                float scale = definition != null && definition.kind == BuildingKind.GuardTower ? 1.1f
                    : definition != null && definition.kind == BuildingKind.Wall ? 1.85f
                    : 2.4f;
                level.transform.localScale *= scale;
            }

            ApplyLevel(true);
        }

        void OnEnable()
        {
            if (!ActiveBuildings.Contains(this))
            {
                ActiveBuildings.Add(this);
            }

            if (health != null)
            {
                health.OnHealthChanged += HandleHealthChanged;
                health.OnDeath += HandleBuildingDeath;
            }
        }

        void OnDisable()
        {
            ActiveBuildings.Remove(this);
            if (health != null)
            {
                health.OnHealthChanged -= HandleHealthChanged;
                health.OnDeath -= HandleBuildingDeath;
            }
        }

        void EnsureCombatComponents()
        {
            if (GetComponent<PostureComponent>() == null)
            {
                var posture = gameObject.AddComponent<PostureComponent>();
                posture.maxPosture = 500f;
            }

            combatant = GetComponent<Combatant>();
            if (combatant == null)
            {
                combatant = gameObject.AddComponent<Combatant>();
            }

            combatant.team = ownerTeam;
            combatant.deathOnPostureBreak = false;
            combatant.defendedPushbackChance = 0f;

            var hurtbox = GetComponent<Hurtbox>();
            if (hurtbox == null)
            {
                hurtbox = gameObject.AddComponent<Hurtbox>();
            }

            hurtbox.owner = combatant;
        }

        public void SetTeam(Team team)
        {
            ownerTeam = team;
            if (combatant != null)
            {
                combatant.team = team;
            }
        }

        public void ResetStructure()
        {
            IsUpgrading = false;
            UpgradeProgress = 0f;
            LastDamagedTime = -100f;
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            ApplyLevel(true);
        }

        /// <summary>
        /// Starts the next level after paying its cost; returns false when busy, capped, or unaffordable.
        /// </summary>
        public bool TryUpgrade()
        {
            if (!IsAlive || IsUpgrading || IsMaxLevel || definition == null || wallet == null)
            {
                return false;
            }

            BuildingLevelDefinition nextLevel = definition.GetLevel(currentLevel + 1);
            if (nextLevel == null || !wallet.TrySpend(nextLevel.upgradeCost))
            {
                return false;
            }

            IsUpgrading = true;
            UpgradeProgress = 0;
            return true;
        }

        public bool TryCancelUpgrade()
        {
            if (!IsUpgrading || definition == null || wallet == null)
            {
                return false;
            }

            BuildingLevelDefinition nextLevel = definition.GetLevel(currentLevel + 1);
            if (nextLevel != null && nextLevel.upgradeCost != null)
            {
                foreach (var cost in nextLevel.upgradeCost)
                {
                    int refund = Mathf.RoundToInt(cost.amount * 0.75f);
                    if (refund > 0) wallet.Add(cost.kind, refund);
                }
            }

            IsUpgrading = false;
            UpgradeProgress = 0f;
            return true;
        }

        public ResourceAmount[] GetRepairCost()
        {
            if (!IsDamaged)
            {
                return Array.Empty<ResourceAmount>();
            }

            float missingFraction = 1f - HealthNormalized;
            int wood = Mathf.Max(5, Mathf.CeilToInt(60f * missingFraction));
            int stone = Mathf.Max(0, Mathf.CeilToInt(40f * missingFraction));
            return stone > 0
                ? new[] { new ResourceAmount(ResourceKind.Wood, wood), new ResourceAmount(ResourceKind.Stone, stone) }
                : new[] { new ResourceAmount(ResourceKind.Wood, wood) };
        }

        public bool TryRepair()
        {
            if (!IsDamaged || wallet == null)
            {
                return false;
            }

            var cost = GetRepairCost();
            if (!wallet.TrySpend(cost))
            {
                return false;
            }

            health.ResetHealth();
            return true;
        }

        public bool TryDemolish()
        {
            if (!canBeDemolished || definition == null || definition.kind == BuildingKind.TownHall)
            {
                return false;
            }

            if (wallet != null && BuildCost != null)
            {
                foreach (var cost in BuildCost)
                {
                    int refund = Mathf.RoundToInt(cost.amount * 0.5f);
                    if (refund > 0) wallet.Add(cost.kind, refund);
                }
            }

            ReleaseOccupiedSlots();
            OnDestroyed?.Invoke(this);
            Destroy(gameObject);
            return true;
        }

        public void SetLevel(int level, bool refillHealth)
        {
            if (IsUpgrading)
            {
                IsUpgrading = false;
                UpgradeProgress = 0f;
            }

            currentLevel = level;
            ApplyLevel(refillHealth);
        }

        void Update()
        {
            if (!IsAlive || !IsUpgrading) return;
            float duration = definition.GetLevel(currentLevel + 1).upgradeDuration;
            UpgradeProgress = Mathf.Clamp01(UpgradeProgress + Time.deltaTime / Mathf.Max(0.05f, duration));
            if (UpgradeProgress < 1f) return;
            currentLevel++;
            IsUpgrading = false;
            ApplyLevel(true);
        }

        void ApplyLevel(bool refillHealth)
        {
            if (definition != null && definition.levels != null && definition.levels.Length > 0)
            {
                currentLevel = Mathf.Clamp(currentLevel, 0, definition.levels.Length - 1);
            }

            for (int i = 0; i < levelVisuals.Length; i++)
            {
                if (levelVisuals[i] != null)
                {
                    levelVisuals[i].SetActive(i == currentLevel);
                }
            }

            BuildingLevelDefinition stats = CurrentStats;
            if (health != null && stats != null)
            {
                health.maxHealth = stats.maxHealth;
                if (refillHealth)
                {
                    health.ResetHealth();
                }

                previousHealth = health.CurrentHealth;
            }

            OnLevelChanged?.Invoke(this);
        }

        void HandleHealthChanged(float current, float max)
        {
            if (previousHealth > current)
            {
                LastDamagedTime = Time.unscaledTime;
            }

            previousHealth = current;
        }

        void HandleBuildingDeath()
        {
            if (canBeDemolished) ReleaseOccupiedSlots();
            OnDestroyed?.Invoke(this);
            if (definition != null && definition.kind != BuildingKind.TownHall && ownerTeam == Team.Player && canBeDemolished)
            {
                gameObject.SetActive(false);
            }
            else if (ownerTeam == Team.Enemy)
            {
                gameObject.SetActive(false);
            }
        }

        void ReleaseOccupiedSlots()
        {
            for (int i = 0; i < OccupiedSlots.Count; i++)
            {
                if (OccupiedSlots[i] != null && OccupiedSlots[i].placedBuilding == this)
                {
                    OccupiedSlots[i].Clear();
                }
            }

            OccupiedSlots.Clear();
        }
    }
}
