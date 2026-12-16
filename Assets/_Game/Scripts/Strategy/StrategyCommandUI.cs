using System;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // StrategyCommandUI exposes the RTS vertical slice and registers player/enemy buildings and barracks.
    public partial class StrategyCommandUI : MonoBehaviour
    {
        public ResourceWallet wallet;
        public BuildingController[] buildings;
        public BarracksTrainer[] barracks;
        public ArmyDeploymentController deployment;
        public BossSiegeEncounter siege;
        public bool visible = true;

        public void RegisterBuilding(BuildingController building)
        {
            if (building == null)
            {
                return;
            }

            if (buildings != null)
            {
                for (int i = 0; i < buildings.Length; i++)
                {
                    if (buildings[i] == building)
                    {
                        return;
                    }
                }
            }

            int length = buildings != null ? buildings.Length : 0;
            Array.Resize(ref buildings, length + 1);
            buildings[length] = building;
            building.OnDestroyed -= HandleBuildingDestroyed;
            building.OnDestroyed += HandleBuildingDestroyed;
            palette?.Prepare(building);
            RefreshNavigation();
        }

        public void RegisterBarracks(BarracksTrainer trainer)
        {
            if (trainer == null)
            {
                return;
            }

            if (barracks != null)
            {
                for (int i = 0; i < barracks.Length; i++)
                {
                    if (barracks[i] == trainer)
                    {
                        return;
                    }
                }
            }

            int length = barracks != null ? barracks.Length : 0;
            Array.Resize(ref barracks, length + 1);
            barracks[length] = trainer;
            SyncBarracksTech(trainer);
        }
    }
}
