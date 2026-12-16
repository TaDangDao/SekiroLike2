using System;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // ResourceProducer converts a building level's per-minute rates into wallet income without spawning pickups.
    public class ResourceProducer : MonoBehaviour
    {
        public BuildingController building;
        public ResourceWallet wallet;
        [Min(0.1f)] public float tickInterval = 1f;

        readonly float[] fractionalIncome = new float[Enum.GetValues(typeof(ResourceKind)).Length];
        float nextTickTime;

        void Awake()
        {
            if (building == null)
            {
                building = GetComponent<BuildingController>();
            }
        }

        void Update()
        {
            if (wallet == null || building == null || !building.IsAlive || building.IsUpgrading || Time.time < nextTickTime)
            {
                return;
            }

            nextTickTime = Time.time + tickInterval;
            BuildingLevelDefinition stats = building.CurrentStats;
            if (stats == null || stats.productionPerMinute == null)
            {
                return;
            }

            foreach (ResourceAmount rate in stats.productionPerMinute)
            {
                int index = (int)rate.kind;
                fractionalIncome[index] += rate.amount * tickInterval / 60f;
                int wholeAmount = Mathf.FloorToInt(fractionalIncome[index]);
                if (wholeAmount <= 0)
                {
                    continue;
                }

                fractionalIncome[index] -= wholeAmount;
                wallet.Add(rate.kind, wholeAmount);
            }
        }
    }
}
