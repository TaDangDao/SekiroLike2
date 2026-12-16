using System;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // TerritoryController changes ownership after a boss victory and reveals prebuilt expansion prefabs/build slots.
    public class TerritoryController : MonoBehaviour
    {
        public string territoryId = "enemy_outpost";
        public string displayName = "Enemy Outpost";
        public Team owner = Team.Enemy;
        public GameObject enemyVisualRoot;
        public GameObject playerVisualRoot;
        public GameObject playerExpansionRoot;
        public ResourceWallet playerWallet;
        public ResourceAmount[] captureReward = Array.Empty<ResourceAmount>();

        public event Action<TerritoryController> OnCaptured;

        public bool IsPlayerOwned => owner == Team.Player;

        void Awake()
        {
            ApplyOwnershipVisuals();
        }

        public bool Capture(Team newOwner)
        {
            return SetOwner(newOwner, true, true);
        }

        public bool SetOwner(Team newOwner, bool grantReward, bool notify)
        {
            if (newOwner == owner)
            {
                return false;
            }

            owner = newOwner;
            ApplyOwnershipVisuals();
            if (newOwner == Team.Player)
            {
                if (grantReward)
                {
                    playerWallet?.Add(captureReward);
                }

                if (notify)
                {
                    OnCaptured?.Invoke(this);
                }
            }

            return true;
        }

        void ApplyOwnershipVisuals()
        {
            bool playerOwned = owner == Team.Player;
            enemyVisualRoot?.SetActive(!playerOwned);
            playerVisualRoot?.SetActive(playerOwned);
            playerExpansionRoot?.SetActive(playerOwned);
        }
    }
}
