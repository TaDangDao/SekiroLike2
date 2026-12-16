using System;
using System.Collections.Generic;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // HexBuildingPlacementController buys and places prebuilt building prefabs onto authored hex slots.
    public class HexBuildingPlacementController : MonoBehaviour
    {
        [Serializable]
        public class BuildOption
        {
            public string displayName;
            public BuildingKind kind;
            public GameObject prefab;
            public ResourceAmount[] buildCost = Array.Empty<ResourceAmount>();
            public Texture2D icon;
            public Color iconTint = Color.white;
            [Range(1, 3)]
            public int footprintCells = 1;
        }

        public bool visible;
        public ResourceWallet wallet;
        public Camera placementCamera;
        public Transform buildingParent;
        public HexBuildSlot[] slots = Array.Empty<HexBuildSlot>();
        public BuildOption[] options = Array.Empty<BuildOption>();
        public UnitDefinition[] defaultUnits = Array.Empty<UnitDefinition>();
        public PrefabPool[] defaultUnitPools = Array.Empty<PrefabPool>();
        public ArmyDeploymentController deployment;
        public PrefabPool projectilePool;
        public StrategyCommandUI strategyUI;
        public float inferredSlotSpacing = 6f;

        static readonly Vector2Int[] AxialDirections =
        {
            new Vector2Int(1, 0),
            new Vector2Int(1, -1),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0),
            new Vector2Int(-1, 1),
            new Vector2Int(0, 1)
        };

        readonly List<HexBuildSlot> highlightedSlots = new List<HexBuildSlot>(3);
        readonly List<HexBuildSlot> footprintSlots = new List<HexBuildSlot>(3);
        BuildOption pendingOption;
        HexBuildSlot hoveredSlot;

        void Awake()
        {
            EnsureSlotCoordinates();
        }

        void OnEnable()
        {
            EnsureSlotCoordinates();
        }

        public BuildOption Pending => pendingOption;

        public void Choose(BuildOption option)
        {
            ClearHover();
            pendingOption = option;
        }

        public bool PlaceAt(Vector3 point)
        {
            ClearHover();
            hoveredSlot = SlotAt(point);
            TryPlacePending();
            if (pendingOption != null && hoveredSlot != null) RefreshPlacementPreview();
            return pendingOption == null;
        }

        public HexBuildSlot SlotAt(Vector3 point)
        {
            HexBuildSlot nearest = null;
            float best = 3.48f * 3.48f;
            foreach (var slot in slots)
            {
                if (slot == null || !slot.isActiveAndEnabled) continue;
                Vector3 delta = slot.transform.position - point;
                float distance = delta.x * delta.x + delta.z * delta.z;
                if (distance >= best) continue;
                nearest = slot;
                best = distance;
            }
            return nearest;
        }

        public void Preview(Vector3 point)
        {
            var next = SlotAt(point);
            if (hoveredSlot == next) return;
            ClearHover();
            hoveredSlot = next;
            if (hoveredSlot != null) RefreshPlacementPreview();
        }

        void ClearHover()
        {
            for (int i = 0; i < highlightedSlots.Count; i++)
            {
                if (highlightedSlots[i] != null)
                {
                    highlightedSlots[i].Refresh(false, false);
                }
            }

            if (hoveredSlot != null && !highlightedSlots.Contains(hoveredSlot))
            {
                hoveredSlot.Refresh(false, false);
            }

            highlightedSlots.Clear();
            hoveredSlot = null;
        }

        internal BuildingController Restore(BuildingKind kind, Vector2Int coordinate)
        {
            Choose(Array.Find(options, option => option.kind == kind));
            hoveredSlot = Array.Find(slots, slot => slot.mapCoordinate == coordinate);
            var anchor = hoveredSlot;
            if (anchor == null || anchor.IsOccupied) { Choose(null); return null; }
            TryPlacePending(true);
            Choose(null);
            return anchor.placedBuilding;
        }

        void TryPlacePending(bool restoring = false)
        {
            if (pendingOption == null || hoveredSlot == null || wallet == null || pendingOption.prefab == null)
            {
                return;
            }

            if (!TryGetFootprint(hoveredSlot, pendingOption.footprintCells, footprintSlots))
            {
                return;
            }

            if (!restoring && !wallet.TrySpend(pendingOption.buildCost))
            {
                return;
            }

            Transform parent = buildingParent != null ? buildingParent : transform;
            Vector3 placementPosition = GetFootprintCenter(footprintSlots);
            GameObject instance = Instantiate(pendingOption.prefab, placementPosition, hoveredSlot.BuildRotation, parent);
            ArmyDeploymentController.ShowOnBoard(instance, parent);
            instance.name = pendingOption.displayName.Replace(" ", string.Empty) + "_Placed";
            BuildingController building = instance.GetComponent<BuildingController>();
            if (building != null)
            {
                building.PlacedAt = hoveredSlot.mapCoordinate;
                building.BuildCost = pendingOption.buildCost;
                building.OccupiedSlots.Clear();
                building.OccupiedSlots.AddRange(footprintSlots);
                ConfigurePlacedBuilding(building);
                for (int i = 0; i < footprintSlots.Count; i++)
                {
                    footprintSlots[i].Place(building);
                }

                strategyUI?.RegisterBuilding(building);
            }

            pendingOption = null;
            ClearHover();
        }

        void RefreshPlacementPreview()
        {
            if (pendingOption == null)
            {
                hoveredSlot.Refresh(true, false);
                highlightedSlots.Add(hoveredSlot);
                return;
            }

            if (TryGetFootprint(hoveredSlot, pendingOption.footprintCells, footprintSlots))
            {
                for (int i = 0; i < footprintSlots.Count; i++)
                {
                    footprintSlots[i].Refresh(true, false);
                    highlightedSlots.Add(footprintSlots[i]);
                }
            }
            else
            {
                hoveredSlot.Refresh(true, true);
                highlightedSlots.Add(hoveredSlot);
            }
        }

        bool TryGetFootprint(HexBuildSlot origin, int requestedCells, List<HexBuildSlot> results)
        {
            results.Clear();
            if (!CanUseSlot(origin))
            {
                return false;
            }

            results.Add(origin);
            int cells = Mathf.Clamp(requestedCells, 1, 3);
            if (cells == 1)
            {
                return true;
            }

            if (cells == 2)
            {
                for (int i = 0; i < AxialDirections.Length; i++)
                {
                    HexBuildSlot neighbor = FindSlot(origin.gridCoordinate + AxialDirections[i]);
                    if (CanUseSlot(neighbor))
                    {
                        results.Add(neighbor);
                        return true;
                    }
                }

                results.Clear();
                return false;
            }

            for (int i = 0; i < AxialDirections.Length; i++)
            {
                HexBuildSlot first = FindSlot(origin.gridCoordinate + AxialDirections[i]);
                HexBuildSlot second = FindSlot(origin.gridCoordinate + AxialDirections[(i + 1) % AxialDirections.Length]);
                if (CanUseSlot(first) && CanUseSlot(second))
                {
                    results.Add(first);
                    results.Add(second);
                    return true;
                }
            }

            results.Clear();
            return false;
        }

        HexBuildSlot FindSlot(Vector2Int coordinate)
        {
            if (slots == null)
            {
                return null;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && slots[i].gridCoordinate == coordinate)
                {
                    return slots[i];
                }
            }

            return null;
        }

        void EnsureSlotCoordinates()
        {
            if (slots == null || slots.Length == 0)
            {
                return;
            }

            HashSet<Vector2Int> uniqueCoordinates = new HashSet<Vector2Int>();
            int validSlots = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                {
                    continue;
                }

                validSlots++;
                uniqueCoordinates.Add(slots[i].gridCoordinate);
            }

            if (validSlots <= 1 || uniqueCoordinates.Count == validSlots)
            {
                return;
            }

            Vector3 center = Vector3.zero;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null)
                {
                    center += slots[i].transform.position;
                }
            }

            center /= validSlots;
            float spacing = Mathf.Max(0.01f, inferredSlotSpacing);
            float rowStep = spacing * 0.8660254f;
            for (int i = 0; i < slots.Length; i++)
            {
                HexBuildSlot slot = slots[i];
                if (slot == null)
                {
                    continue;
                }

                Vector3 delta = slot.transform.position - center;
                int r = Mathf.RoundToInt(delta.z / rowStep);
                int q = Mathf.RoundToInt(delta.x / spacing - r * 0.5f);
                slot.gridCoordinate = new Vector2Int(q, r);
            }
        }

        static bool CanUseSlot(HexBuildSlot slot)
        {
            return slot != null && !slot.IsOccupied;
        }

        static Vector3 GetFootprintCenter(List<HexBuildSlot> footprint)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < footprint.Count; i++)
            {
                sum += footprint[i].BuildPosition;
            }

            return footprint.Count > 0 ? sum / footprint.Count : Vector3.zero;
        }

        void ConfigurePlacedBuilding(BuildingController building)
        {
            building.wallet = wallet;

            ResourceProducer producer = building.GetComponent<ResourceProducer>();
            if (producer != null)
            {
                producer.wallet = wallet;
                producer.building = building;
            }

            BarracksTrainer trainer = building.GetComponent<BarracksTrainer>();
            if (trainer != null)
            {
                trainer.wallet = wallet;
                trainer.building = building;
                trainer.units = defaultUnits;
                trainer.unitPools = defaultUnitPools;
                trainer.projectilePool = projectilePool;
                trainer.deployment = deployment;
                strategyUI?.RegisterBarracks(trainer);
            }

            DefenseTower tower = building.GetComponent<DefenseTower>();
            if (tower != null)
            {
                tower.building = building;
                tower.projectilePool = projectilePool;
            }
        }
    }
}
