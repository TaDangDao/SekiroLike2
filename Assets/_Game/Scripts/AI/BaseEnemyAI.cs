using System.Collections;
using SekiroLike.Combat;
using SekiroLike.Core;
using SekiroLike.UI;
using UnityEngine;

namespace SekiroLike.AI
{
    // BaseEnemyAI is a compact state machine for detect, chase, attack, stagger, and death.
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Combatant))]
    public class BaseEnemyAI : MonoBehaviour
    {
        public enum EnemyState
        {
            Idle,
            Chase,
            Attack,
            Stagger,
            Dead
        }

        public Transform target;
        public Hitbox meleeHitbox;
        public float detectionRange = 16f;
        public float attackRange = 2.2f;
        public float moveSpeed = 3.2f;
        public float turnSpeed = 10f;
        public float attackCooldown = 1.4f;
        public float healthDamage = 12f;
        public float postureDamage = 18f;
        public float windupTime = 0.35f;
        public float activeTime = 0.18f;
        public float recoveryTime = 0.45f;
        public bool attackIsPierce;

        public EnemyState State { get; private set; }

        CharacterController controller;
        Combatant combatant;
        CharacterAnimatorBridge animatorBridge;
        PierceAttackWarningUI pierceWarningUI;
        float nextAttackTime;
        bool attackRunning;

        void Awake()
        {
            // Awake caches the movement, combat, and animation components used by the state machine.
            controller = GetComponent<CharacterController>();
            combatant = GetComponent<Combatant>();
            animatorBridge = GetComponent<CharacterAnimatorBridge>();
            pierceWarningUI = GetComponent<PierceAttackWarningUI>();
            if (pierceWarningUI == null)
            {
                pierceWarningUI = gameObject.AddComponent<PierceAttackWarningUI>();
            }

            if (meleeHitbox != null)
            {
                meleeHitbox.owner = combatant;
            }
        }

        void Start()
        {
            // Start acquires the player after the scene has had a chance to spawn all combatants.
            AcquireTarget();
        }

        void Update()
        {
            // Update advances the simple AI state machine in priority order: death, stagger, target, range, attack, chase.
            if (combatant.IsDead)
            {
                State = EnemyState.Dead;
                return;
            }

            if (combatant.IsStaggered)
            {
                State = EnemyState.Stagger;
                return;
            }

            if (target == null)
            {
                AcquireTarget();
                State = EnemyState.Idle;
                return;
            }

            float distance = Vector3.Distance(transform.position, target.position);
            // Distance gates detection and attack range so the enemy can idle outside the encounter radius.
            if (distance > detectionRange)
            {
                State = EnemyState.Idle;
                return;
            }

            FaceTarget();

            if (distance <= attackRange && Time.time >= nextAttackTime && !attackRunning)
            {
                StartCoroutine(AttackRoutine());
                return;
            }

            if (!attackRunning)
            {
                State = EnemyState.Chase;
                Vector3 direction = target.position - transform.position;
                direction.y = 0f;
                controller.SimpleMove(direction.normalized * moveSpeed);
                animatorBridge?.ReportLocomotionSpeed(moveSpeed);
            }
            else
            {
                animatorBridge?.ReportLocomotionSpeed(0f);
            }
        }

        void AcquireTarget()
        {
            // AcquireTarget searches all active Combatants and selects the living player team member as the enemy target.
            Combatant[] combatants = FindObjectsByType<Combatant>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (Combatant candidate in combatants)
            {
                if (candidate.team == Team.Player && !candidate.IsDead)
                {
                    target = candidate.transform;
                    return;
                }
            }
        }

        void FaceTarget()
        {
            // FaceTarget rotates only on the horizontal plane so the enemy does not tilt up or down.
            Vector3 direction = target.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f)
            {
                return;
            }

            Quaternion rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotation, turnSpeed * Time.deltaTime);
        }

        IEnumerator AttackRoutine()
        {
            // AttackRoutine uses windup, active, and recovery timings to make enemy attacks readable and parryable.
            attackRunning = true;
            State = EnemyState.Attack;
            nextAttackTime = Time.time + attackCooldown;
            animatorBridge?.PlayAttack(0, windupTime + activeTime + recoveryTime);
            if (attackIsPierce)
            {
                pierceWarningUI?.Show(windupTime + activeTime);
            }

            yield return new WaitForSeconds(windupTime);

            if (meleeHitbox != null)
            {
                // The hitbox is enabled only during activeTime so the player can punish whiffs during recovery.
                meleeHitbox.SetDamage(healthDamage, postureDamage, 0.7f, true, attackIsPierce);
                meleeHitbox.EnableFor(activeTime);
            }

            yield return new WaitForSeconds(activeTime + recoveryTime);
            attackRunning = false;
        }

        void OnDrawGizmosSelected()
        {
            // OnDrawGizmosSelected shows detection and attack radii for tuning in the Scene view.
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
