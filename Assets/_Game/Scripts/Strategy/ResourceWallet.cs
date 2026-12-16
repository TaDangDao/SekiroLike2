using System;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // ResourceWallet owns faction resources and performs atomic affordability checks for upgrades and training.
    public class ResourceWallet : MonoBehaviour
    {
        public ResourceAmount[] startingResources = Array.Empty<ResourceAmount>();

        public event Action<ResourceKind, int> OnResourceChanged;

        readonly int[] balances = new int[Enum.GetValues(typeof(ResourceKind)).Length];

        void Awake()
        {
            ResetToStartingResources();
        }

        public int Get(ResourceKind kind)
        {
            return balances[(int)kind];
        }

        public void Add(ResourceKind kind, int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            int index = (int)kind;
            balances[index] += amount;
            OnResourceChanged?.Invoke(kind, balances[index]);
        }

        public void Add(ResourceAmount[] amounts)
        {
            if (amounts == null)
            {
                return;
            }

            foreach (ResourceAmount amount in amounts)
            {
                Add(amount.kind, amount.amount);
            }
        }

        public void Set(ResourceKind kind, int amount)
        {
            int index = (int)kind;
            balances[index] = Mathf.Max(0, amount);
            OnResourceChanged?.Invoke(kind, balances[index]);
        }

        public void ResetToStartingResources()
        {
            Array.Clear(balances, 0, balances.Length);
            foreach (ResourceAmount resource in startingResources)
            {
                Set(resource.kind, resource.amount);
            }
        }

        public bool CanAfford(ResourceAmount[] costs)
        {
            if (costs == null)
            {
                return true;
            }

            foreach (ResourceAmount cost in costs)
            {
                if (balances[(int)cost.kind] < cost.amount)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Deducts every cost only when the complete transaction is affordable.
        /// </summary>
        public bool TrySpend(ResourceAmount[] costs)
        {
            if (!CanAfford(costs))
            {
                return false;
            }

            if (costs == null)
            {
                return true;
            }

            foreach (ResourceAmount cost in costs)
            {
                int index = (int)cost.kind;
                balances[index] -= cost.amount;
                OnResourceChanged?.Invoke(cost.kind, balances[index]);
            }

            return true;
        }
    }
}
