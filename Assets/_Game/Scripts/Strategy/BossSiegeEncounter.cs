using System.Collections.Generic;
using SekiroLike.AI;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // BossSiegeEncounter converts an army's arrival into a Sekiro duel and captures the territory on boss death.
    public class BossSiegeEncounter : MonoBehaviour
    {
        public TerritoryController territory;
        public GameObject bossRoot;
        public Combatant boss;
        public Transform playerStart;
        public Transform armyHoldPoint;
        public Collider[] arenaBarriers;
        public Renderer[] arenaBarrierRenderers;
        [Min(1)] public int requiredArmySize = 3;
        public bool bossStartsInactive = true;

        readonly HashSet<ArmyUnitAI> arrivedUnits = new HashSet<ArmyUnitAI>();

        public bool IsActive { get; private set; }
        public bool IsComplete { get; private set; }
        public int ArrivedArmyCount => arrivedUnits.Count;

        void Awake()
        {
            if (bossStartsInactive && bossRoot != null)
            {
                bossRoot.SetActive(false);
            }

            SetBarriers(false);
        }

        /// <summary>
        /// Records a soldier at the enemy stronghold and starts the duel once the army threshold is met.
        /// </summary>
        public void ReportArmyArrival(ArmyUnitAI unit)
        {
            if (unit == null || unit.Team != Team.Player || IsActive || IsComplete)
            {
                return;
            }

            arrivedUnits.Add(unit);
            if (armyHoldPoint != null)
            {
                unit.SetMoveOrder(armyHoldPoint);
            }

            if (arrivedUnits.Count >= requiredArmySize)
            {
                BeginEncounter();
            }
        }

        public void BeginEncounter()
        {
            if (IsActive || IsComplete || bossRoot == null)
            {
                return;
            }

            IsActive = true;
            bossRoot.SetActive(true);
            if (boss == null)
            {
                boss = bossRoot.GetComponent<Combatant>();
            }

            Combatant player = FindPlayer();
            if (player != null && playerStart != null)
            {
                CharacterController controller = player.GetComponent<CharacterController>();
                if (controller != null)
                {
                    controller.enabled = false;
                }

                player.transform.SetPositionAndRotation(playerStart.position, playerStart.rotation);
                if (controller != null)
                {
                    controller.enabled = true;
                }

                BossEnemyAI bossAI = bossRoot.GetComponent<BossEnemyAI>();
                if (bossAI != null)
                {
                    bossAI.target = player.transform;
                }
            }

            if (boss != null && boss.Health != null)
            {
                boss.ResetCombatState();
                boss.Health.OnDeath += CompleteEncounter;
            }

            SetBarriers(true);
        }

        public void ResetEncounter()
        {
            arrivedUnits.Clear();
            IsActive = false;
            IsComplete = false;
            SetBarriers(false);
            if (boss != null && boss.Health != null)
            {
                boss.Health.OnDeath -= CompleteEncounter;
                boss.ResetCombatState();
            }

            if (bossStartsInactive && bossRoot != null)
            {
                bossRoot.SetActive(false);
            }
        }

        void CompleteEncounter()
        {
            if (IsComplete)
            {
                return;
            }

            IsActive = false;
            IsComplete = true;
            if (boss != null && boss.Health != null)
            {
                boss.Health.OnDeath -= CompleteEncounter;
            }

            SetBarriers(false);
            territory?.Capture(Team.Player);
        }

        Combatant FindPlayer()
        {
            Combatant[] combatants = FindObjectsByType<Combatant>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (Combatant candidate in combatants)
            {
                if (candidate.team == Team.Player && candidate.GetComponent<SekiroLike.Player.PlayerMovement>() != null && !candidate.IsDead)
                {
                    return candidate;
                }
            }

            return null;
        }

        void SetBarriers(bool active)
        {
            if (arenaBarriers != null)
            {
                foreach (Collider barrier in arenaBarriers)
                {
                    if (barrier != null)
                    {
                        barrier.enabled = active;
                    }
                }
            }

            if (arenaBarrierRenderers != null)
            {
                foreach (Renderer barrier in arenaBarrierRenderers)
                {
                    if (barrier != null)
                    {
                        barrier.enabled = active;
                    }
                }
            }
        }
    }
}
