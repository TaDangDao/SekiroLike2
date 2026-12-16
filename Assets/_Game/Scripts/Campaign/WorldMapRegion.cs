using System;
using SekiroLike.Core;
using SekiroLike.Strategy;
using UnityEngine;

namespace SekiroLike.Campaign
{
    public class WorldMapRegion : MonoBehaviour
    {
        public string regionId = "region";
        public string displayName = "Region";
        public Team startingOwner = Team.Enemy;
        public Team owner = Team.Enemy;
        public TerritoryController linkedTerritory;
        public BossSiegeEncounter siegeEncounter;
        public Transform detailEntryPoint;
        public GameObject detailRoot;
        public Vector2Int[] provinceCells = Array.Empty<Vector2Int>();
        public bool IsPlayerOwned => owner == Team.Player;
        public bool HasCombatChallenge => !IsPlayerOwned && CampaignFront.Commander(regionId) != null;

        public Vector2Int[] GetProvinceCells()
        {
            return provinceCells ?? Array.Empty<Vector2Int>();
        }

        void Awake()
        {
            if (linkedTerritory != null)
            {
                owner = linkedTerritory.owner;
            }
        }

        void OnEnable()
        {
            if (linkedTerritory != null)
            {
                linkedTerritory.OnCaptured += HandleLinkedTerritoryCaptured;
            }
        }

        void OnDisable()
        {
            if (linkedTerritory != null)
            {
                linkedTerritory.OnCaptured -= HandleLinkedTerritoryCaptured;
            }
        }

        public void ResetToStartingOwner()
        {
            SetOwner(startingOwner, false);
            if (linkedTerritory != null)
            {
                linkedTerritory.SetOwner(startingOwner, false, false);
            }
        }

        public void SetOwner(Team newOwner, bool syncTerritory)
        {
            owner = newOwner;
            if (syncTerritory && linkedTerritory != null)
            {
                linkedTerritory.SetOwner(newOwner, false, false);
            }
        }

        void HandleLinkedTerritoryCaptured(TerritoryController territory)
        {
            owner = territory.owner;
        }
    }
}
