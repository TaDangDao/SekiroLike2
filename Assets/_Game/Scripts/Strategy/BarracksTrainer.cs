using System.Collections.Generic;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // BarracksTrainer pays for queued units, supports multiple unit types, rally points, and queue cancellation.
    public class BarracksTrainer : MonoBehaviour
    {
        public BuildingController building;
        public ResourceWallet wallet;
        public UnitDefinition[] units;
        public PrefabPool[] unitPools;
        public PrefabPool projectilePool;
        public Transform spawnPoint;
        public ArmyDeploymentController deployment;
        [Min(1)] public int maxQueueSize = 5;

        readonly Queue<int> queue = new Queue<int>();
        float elapsed;
        Vector3 customRallyPoint;
        bool hasCustomRally;

        internal float TechDamageMultiplier { get; set; } = 1f;
        internal float TechHealthMultiplier { get; set; } = 1f;
        internal float TechTrainSpeedMultiplier { get; set; } = 1f;

        public int QueueCount => queue.Count;
        public float TrainingProgress { get; private set; }
        public int CurrentTrainingIndex => queue.Count > 0 ? queue.Peek() : -1;
        public Vector3 RallyPoint => hasCustomRally ? customRallyPoint
            : deployment != null && deployment.rallyPoint != null ? deployment.rallyPoint.position
            : transform.position + Vector3.right * 6f;

        public void SetRallyPoint(Vector3 point)
        {
            customRallyPoint = point;
            hasCustomRally = true;
        }

        public int QueuedPopulationCost()
        {
            int total = 0;
            foreach (int index in queue)
            {
                if (units != null && index >= 0 && index < units.Length && units[index] != null)
                {
                    total += units[index].populationCost;
                }
                else
                {
                    total += 1;
                }
            }

            return total;
        }

        public void CopyQueue(List<int> destination)
        {
            destination.Clear();
            foreach (int index in queue)
            {
                destination.Add(index);
            }
        }

        /// <summary>
        /// Pays for and appends a unit type to the training queue.
        /// </summary>
        public bool QueueUnit(int unitIndex)
        {
            if (!isActiveAndEnabled || building == null || !building.IsAlive || building.IsUpgrading || wallet == null ||
                units == null || unitPools == null || unitIndex < 0 || unitIndex >= units.Length || unitIndex >= unitPools.Length ||
                QueueCount >= maxQueueSize)
            {
                return false;
            }

            UnitDefinition definition = units[unitIndex];
            if (definition == null || unitPools[unitIndex] == null || !wallet.TrySpend(definition.trainingCost))
            {
                return false;
            }

            queue.Enqueue(unitIndex);
            return true;
        }

        public bool CancelAt(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= queue.Count || wallet == null)
            {
                return false;
            }

            int[] items = queue.ToArray();
            int removedUnit = items[slotIndex];
            queue.Clear();
            for (int i = 0; i < items.Length; i++)
            {
                if (i != slotIndex) queue.Enqueue(items[i]);
            }

            if (slotIndex == 0)
            {
                elapsed = 0f;
                TrainingProgress = 0f;
            }

            if (units != null && removedUnit >= 0 && removedUnit < units.Length && units[removedUnit] != null)
            {
                wallet.Add(units[removedUnit].trainingCost);
            }

            return true;
        }

        // Keep the paid queue when the region root is temporarily hidden.
        void Update()
        {
            if (queue.Count == 0 || building == null || !building.IsAlive || building.IsUpgrading) return;
            int index = queue.Peek();
            if (units == null || index < 0 || index >= units.Length || units[index] == null)
            {
                queue.Dequeue();
                return;
            }

            float speed = (building.CurrentStats != null ? building.CurrentStats.trainingSpeedMultiplier : 1f) * Mathf.Max(0.5f, TechTrainSpeedMultiplier);
            elapsed += Time.deltaTime * Mathf.Max(0.1f, speed);
            TrainingProgress = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, units[index].trainingDuration));
            if (TrainingProgress < 1f || !Spawn(index)) return;
            queue.Dequeue();
            TrainingProgress = elapsed = 0f;
        }

        internal int[] Pending => queue.ToArray();

        internal void Restore(int[] paid, float progress)
        {
            if (paid == null || paid.Length == 0) return;
            queue.Clear();
            foreach (var index in paid)
                if (index >= 0 && index < units.Length && index < unitPools.Length) queue.Enqueue(index);
            if (queue.Count > 0)
                elapsed = Mathf.Clamp01(progress) * units[queue.Peek()].trainingDuration;
        }

        public bool Spawn(int index)
        {
            if (units == null || unitPools == null || index < 0 || index >= units.Length || index >= unitPools.Length)
            {
                return false;
            }

            var pool = unitPools[index];
            var def = units[index];
            if (pool == null) return false;

            Vector3 rally = RallyPoint;
            Vector3 direction = rally - transform.position;
            direction.y = 0f;
            Vector3 exit = spawnPoint != null ? spawnPoint.position : transform.position + transform.forward * 4f;
            if (direction.sqrMagnitude > 1f)
            {
                exit = transform.position + direction.normalized * 4.2f;
            }

            int spreadIndex = deployment != null ? deployment.ActiveUnitCount : 0;
            Vector3 sideOffset = Quaternion.Euler(0f, 90f, 0f) * (direction.sqrMagnitude > 0.1f ? direction.normalized : Vector3.forward);
            exit += sideOffset * ((spreadIndex % 3 - 1) * 1.4f);

            var instance = pool.Rent(exit, spawnPoint != null ? spawnPoint.rotation : transform.rotation);
            if (instance == null) return false;
            Transform board = deployment != null && deployment.rallyPoint != null ? deployment.rallyPoint.parent : transform.parent;
            ArmyDeploymentController.ShowOnBoard(instance, board);

            var ai = instance.GetComponent<ArmyUnitAI>();
            ai.PrepareForSpawn(Team.Player, pool, null);
            ai.ApplyDefinition(def, TechDamageMultiplier, TechHealthMultiplier, projectilePool);
            if (deployment != null)
            {
                deployment.Register(ai, rally);
            }

            return true;
        }
    }
}
