using System.Collections.Generic;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // ArmyDeploymentController tracks trained soldiers, population capacity, and group dispatches.
    public class ArmyDeploymentController : MonoBehaviour
    {
        internal HexRoute Navigation { get; set; }
        public Transform rallyPoint;
        public Transform assaultTarget;
        public int baseMaxPopulation = 14;

        readonly List<ArmyUnitAI> units = new List<ArmyUnitAI>();

        public IReadOnlyList<ArmyUnitAI> Units => units;
        public int ActiveUnitCount => units.Count;

        public int UsedPopulation
        {
            get
            {
                int total = 0;
                for (int i = 0; i < units.Count; i++)
                {
                    var u = units[i];
                    if (u == null || !u.Alive) continue;
                    total += u.Definition != null ? u.Definition.populationCost : 1;
                }
                return total;
            }
        }

        public int MaxPopulation
        {
            get
            {
                int bonus = 0;
                for (int i = 0; i < BuildingController.ActiveBuildings.Count; i++)
                {
                    var b = BuildingController.ActiveBuildings[i];
                    if (b == null || !b.isActiveAndEnabled || !b.IsAlive || b.ownerTeam != Core.Team.Player) continue;
                    if (b.CurrentStats != null) bonus += b.CurrentStats.populationBonus;
                }

                // The starter keep and farm already contribute eight places.
                return Mathf.Max(1, baseMaxPopulation - 8 + bonus);
            }
        }

        public void Register(ArmyUnitAI unit)
        {
            Register(unit, rallyPoint != null ? rallyPoint.position : unit.transform.position);
        }

        public void Register(ArmyUnitAI unit, Vector3 targetRally)
        {
            if (unit == null || units.Contains(unit))
            {
                return;
            }

            units.Add(unit);
            unit.BindDeployment(this);
            unit.Navigation = Navigation;
            int i = units.Count - 1;
            Vector3 offset = new Vector3((i % 4 - 1.5f) * 2.85f, 0f, (i / 4) * 2.85f);
            unit.Order(targetRally + offset, UnitOrderMode.Move);
        }

        public static void ShowOnBoard(GameObject instance, Transform board)
        {
            if (board == null) return;
            instance.transform.SetParent(board, true);
            foreach (Transform part in instance.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = board.gameObject.layer;
        }

        public void Unregister(ArmyUnitAI unit)
        {
            units.Remove(unit);
        }

        /// <summary>
        /// Sends every living trained soldier toward the configured enemy stronghold.
        /// </summary>
        public bool DispatchAll()
        {
            if (assaultTarget == null || units.Count == 0)
            {
                return false;
            }

            for (int i = units.Count - 1; i >= 0; i--)
            {
                ArmyUnitAI unit = units[i];
                if (unit == null)
                {
                    units.RemoveAt(i);
                    continue;
                }

                unit.SetMoveOrder(assaultTarget);
            }

            return true;
        }
    }
}
