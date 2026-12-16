using System.Collections;
using System.Collections.Generic;
using SekiroLike.Combat;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // ArmyUnitAI moves pooled soldiers by RTS orders, fights hostile units/structures, and supports stances and queues.
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(HealthComponent))]
    [RequireComponent(typeof(PostureComponent))]
    [RequireComponent(typeof(Combatant))]
    public class ArmyUnitAI : MonoBehaviour
    {
        struct QueuedOrder
        {
            public Vector3 point;
            public UnitOrderMode mode;
            public Combatant focus;
        }

        public float moveSpeed = 3.8f;
        public float turnSpeed = 11f;
        public float detectionRange = 10f;
        public float attackRange = 1.9f;
        public float attackCooldown = 1.05f;
        public float windupTime = 0.25f;
        public float healthDamage = 11f;
        public float postureDamage = 12f;
        public float deathReturnDelay = 1.4f;
        public bool isRanged;
        public float projectileSpeed = 20f;
        public float blockChance = 0.2f;
        public float structureDamageMultiplier = 1f;

        public bool HasOrder { get; private set; }
        public bool HasArrived { get; private set; }
        public Team Team => combatant != null ? combatant.team : Team.Neutral;
        public UnitDefinition Definition { get; private set; }
        public UnitRole Role { get; private set; } = UnitRole.Infantry;
        public string DisplayName { get; private set; } = "Ashigaru";
        public UnitOrderMode OrderMode { get; private set; } = UnitOrderMode.Idle;
        public UnitStance Stance { get; private set; } = UnitStance.Aggressive;
        public Combatant CurrentTarget => combatTarget;
        public int QueuedCount => orderQueue.Count;
        public bool HasRallyBuff => Time.time < buffUntil;
        public float AttackDamage => healthDamage * techDamageMultiplier * (HasRallyBuff ? buffDamageMultiplier : 1f);
        public PrefabPool ProjectilePool { get; set; }

        static readonly ArmySpatialGrid grid = new();
        readonly List<ArmyUnitAI> nearby = new(16);
        readonly Queue<QueuedOrder> orderQueue = new Queue<QueuedOrder>();
        readonly Stack<Vector3> path = new Stack<Vector3>();

        MaterialPropertyBlock tint;
        Renderer[] uniform;
        CharacterController controller;
        Combatant combatant;
        HealthComponent health;
        CharacterAnimatorBridge animatorBridge;

        Combatant combatTarget;
        Transform moveTarget;
        Vector3 destination;
        Vector3 anchorPoint;
        Vector3 patrolStart;
        Vector3 patrolEnd;
        internal HexRoute Navigation { get; set; }

        Vector3 velocity;
        Vector3 chaseGoal;
        float nextChasePlan;
        public Vector3 Waypoint => path.Count > 0 ? path.Peek() : Destination;
        internal void BindDeployment(ArmyDeploymentController owner) => deployment = owner;

        float nextScan;
        float blockedFor;
        Vector3 checkpoint;
        float nextAttackTime;
        bool attacking;
        bool returning;
        int comboIndex;

        float baseMaxHealth = 65f;
        float techDamageMultiplier = 1f;
        float techHealthMultiplier = 1f;
        float buffUntil;
        float buffDamageMultiplier = 1f;
        float buffSpeedMultiplier = 1f;
        float guardWindowUntil;

        public float Vitality => health != null ? health.Normalized : 0f;
        public bool Alive => !returning && health != null && !health.IsDead && isActiveAndEnabled;
        public Vector3 Destination => moveTarget != null ? moveTarget.position : destination;

        ArmyDeploymentController deployment;
        PrefabPool originPool;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            // Keep the authored colours of skin, hair, eyes and held items.
            var clothing = new List<Renderer>(2);
            foreach (var part in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                part.updateWhenOffscreen = false;
                if (part.gameObject.activeSelf && (part.name.StartsWith("Body") || part.name.StartsWith("Cloak")))
                    clothing.Add(part);
            }
            foreach (var rig in GetComponentsInChildren<Animator>(true))
                rig.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            uniform = clothing.ToArray();
            tint = new MaterialPropertyBlock();
            combatant = GetComponent<Combatant>();
            health = GetComponent<HealthComponent>();
            animatorBridge = GetComponentInChildren<CharacterAnimatorBridge>(true);

            var visual = transform.Find("SoldierVisual");
            if (visual != null && animatorBridge == null)
            {
                visual.localScale *= 1.55f;
            }

            if (health != null)
            {
                baseMaxHealth = health.maxHealth;
            }
        }

        void OnEnable()
        {
            grid.Register(this);

            if (health != null)
            {
                health.OnDeath += HandleDeath;
                attacking = false;
                if (returning) StartCoroutine(ReturnAfterDeath());
                else if (combatant != null && combatant.IsStaggered) combatant.TriggerStagger(0.12f, true);
            }
        }

        void OnDisable()
        {
            grid.Remove(this);
            if (health != null)
            {
                health.OnDeath -= HandleDeath;
            }
        }

        /// <summary>
        /// Resets a pooled unit for a faction and registers it with the owning deployment controller.
        /// </summary>
        public void PrepareForSpawn(Team team, PrefabPool pool, ArmyDeploymentController ownerDeployment)
        {
            StopAllCoroutines();
            attacking = false;
            returning = false;
            combatTarget = null;
            path.Clear();
            orderQueue.Clear();
            blockedFor = 0f;
            moveTarget = null;
            HasOrder = false;
            HasArrived = false;
            OrderMode = UnitOrderMode.Idle;
            Stance = UnitStance.Aggressive;
            velocity = Vector3.zero;
            nextChasePlan = 0;
            anchorPoint = transform.position;
            checkpoint = transform.position;
            buffUntil = 0f;
            buffDamageMultiplier = 1f;
            buffSpeedMultiplier = 1f;
            guardWindowUntil = 0f;

            originPool = pool;
            deployment = ownerDeployment;
            combatant.team = team;
            combatant.deathOnPostureBreak = false;
            combatant.playerPostureBreakStunDuration = 0.65f;
            combatant.IsBlocking = false;
            combatant.IsDeflectActive = false;
            nextScan = Time.time + (GetInstanceID() & 7) * 0.015f;

            Color factionTint = team == Team.Player
                ? new Color(0.84f, 0.96f, 1f, 1f)
                : new Color(1f, 0.62f, 0.56f, 1f);
            tint.SetColor("_BaseColor", factionTint);
            foreach (var renderer in uniform)
            {
                if (renderer != null) renderer.SetPropertyBlock(tint);
            }

            combatant.ResetCombatState();
            nextAttackTime = 0f;
            if (controller != null)
            {
                controller.enabled = true;
            }

            deployment?.Register(this);
        }

        public void ApplyDefinition(UnitDefinition def, float damageMult = 1f, float healthMult = 1f, PrefabPool arrowPool = null)
        {
            Definition = def;
            techDamageMultiplier = Mathf.Max(0.5f, damageMult);
            techHealthMultiplier = Mathf.Max(0.5f, healthMult);
            if (arrowPool != null)
            {
                ProjectilePool = arrowPool;
            }

            if (def == null)
            {
                return;
            }

            Role = def.role;
            DisplayName = def.displayName;
            moveSpeed = def.moveSpeed;
            healthDamage = def.attackDamage;
            postureDamage = def.postureDamage;
            attackRange = def.attackRange;
            attackCooldown = def.attackCooldown;
            windupTime = def.windupTime;
            detectionRange = def.detectionRange;
            isRanged = def.isRanged;
            projectileSpeed = def.projectileSpeed;
            blockChance = def.blockChance;
            structureDamageMultiplier = def.structureDamageMultiplier;
            baseMaxHealth = def.maxHealth;

            if (health != null)
            {
                health.maxHealth = Mathf.Round(baseMaxHealth * techHealthMultiplier);
                health.ResetHealth();
            }
        }

        public void RefreshTechMultipliers(float damageMult, float healthMult)
        {
            float oldRatio = Vitality;
            techDamageMultiplier = Mathf.Max(0.5f, damageMult);
            techHealthMultiplier = Mathf.Max(0.5f, healthMult);
            if (health != null && Alive)
            {
                health.maxHealth = Mathf.Round(baseMaxHealth * techHealthMultiplier);
                health.ResetHealth();
                if (oldRatio < 0.999f)
                {
                    health.TakeDamage(health.maxHealth * (1f - oldRatio));
                }
            }
        }

        public void ApplyRallyBuff(float duration, float damageMult, float speedMult)
        {
            buffUntil = Mathf.Max(buffUntil, Time.time + duration);
            buffDamageMultiplier = Mathf.Max(buffDamageMultiplier, damageMult);
            buffSpeedMultiplier = Mathf.Max(buffSpeedMultiplier, speedMult);
        }

        /// <summary>
        /// Assigns a prefab-backed soldier to move toward a rally or assault transform.
        /// </summary>
        public void SetMoveOrder(Transform targetTransform)
        {
            orderQueue.Clear();
            path.Clear();
            moveTarget = targetTransform;
            OrderMode = targetTransform != null ? UnitOrderMode.AttackMove : UnitOrderMode.Idle;
            HasOrder = targetTransform != null;
            HasArrived = false;
            combatTarget = null;
            if (targetTransform != null)
            {
                anchorPoint = targetTransform.position;
                PlanNavigation(targetTransform.position);
            }
        }

        public void Order(Vector3 point, bool retreat = false, bool hold = false, Combatant focus = null)
        {
            UnitOrderMode mode = hold ? UnitOrderMode.Hold
                : retreat ? UnitOrderMode.Retreat
                : focus != null ? UnitOrderMode.AttackTarget
                : UnitOrderMode.Move;
            Order(point, mode, focus, false);
        }

        public void Order(Vector3 point, UnitOrderMode mode, Combatant focus = null, bool appendQueue = false)
        {
            if (appendQueue && (HasOrder || OrderMode == UnitOrderMode.AttackTarget) && mode != UnitOrderMode.Hold)
            {
                orderQueue.Enqueue(new QueuedOrder { point = point, mode = mode, focus = focus });
                return;
            }

            orderQueue.Clear();
            ApplyOrder(point, mode, focus);
        }

        public void Stop()
        {
            orderQueue.Clear();
            path.Clear();
            moveTarget = null;
            combatTarget = null;
            HasOrder = false;
            HasArrived = false;
            OrderMode = UnitOrderMode.Idle;
            anchorPoint = transform.position;
            SetGuardState(false, false);
            animatorBridge?.ReportLocomotionSpeed(0f);
        }

        public void SetStance(UnitStance stance)
        {
            Stance = stance;
            if (stance == UnitStance.StandGround)
            {
                OrderMode = UnitOrderMode.Hold;
                HasOrder = false;
                path.Clear();
                orderQueue.Clear();
                anchorPoint = transform.position;
            }
            else if (OrderMode == UnitOrderMode.Hold)
            {
                OrderMode = UnitOrderMode.Idle;
            }
        }

        void ApplyOrder(Vector3 point, UnitOrderMode mode, Combatant focus)
        {
            moveTarget = null;
            path.Clear();
            if (focus == null && mode != UnitOrderMode.Hold && Navigation != null)
                point = Navigation.ReachablePoint(point);
            destination = point;
            anchorPoint = point;
            nextChasePlan = 0;
            if (mode == UnitOrderMode.AttackTarget) Stance = UnitStance.Aggressive;
            OrderMode = mode;
            HasArrived = false;

            if (mode == UnitOrderMode.Hold)
            {
                HasOrder = false;
                combatTarget = null;
                anchorPoint = transform.position;
                return;
            }

            if (mode == UnitOrderMode.Patrol)
            {
                patrolStart = transform.position;
                patrolEnd = point;
                HasOrder = true;
                combatTarget = null;
                PlanNavigation(destination);
                return;
            }

            if (mode == UnitOrderMode.AttackTarget && focus != null && !focus.IsDead && focus.isActiveAndEnabled)
            {
                combatTarget = focus;
                HasOrder = false;
                return;
            }

            if (mode == UnitOrderMode.AttackTarget) OrderMode = UnitOrderMode.AttackMove;
            combatTarget = null;
            HasOrder = true;
            PlanNavigation(point);
        }

        void PlanNavigation(Vector3 targetPoint)
        {
            path.Clear();
            if (Navigation != null && !Navigation.HasClearPath(transform.position, targetPoint))
            {
                Navigation.Plan(transform.position, targetPoint, path);
            }
        }

        public void ReturnToPool()
        {
            deployment?.Unregister(this);
            originPool?.Return(gameObject);
        }

        void Update()
        {
            if (Time.deltaTime <= 0) return;
            if (returning || combatant.IsDead || combatant.IsStaggered)
            {
                SetGuardState(false, false);
                return;
            }

            if (OrderMode == UnitOrderMode.Retreat && HasOrder)
            {
                SetGuardState(false, false);
                TickMovement();
                return;
            }

            ValidateTarget();

            bool canAutoEngage = OrderMode != UnitOrderMode.Move;
            if (combatTarget == null && canAutoEngage && Time.time >= nextScan)
            {
                nextScan = Time.time + 0.14f;
                combatTarget = FindBestHostile();
                if (combatTarget != null)
                {
                    path.Clear();
                    nextChasePlan = 0;
                }
            }

            if (combatTarget != null)
            {
                TickCombat();
                return;
            }

            SetGuardState(false, false);
            if (!attacking && HasOrder)
            {
                TickMovement();
            }
            else
            {
                animatorBridge?.ReportLocomotionSpeed(0f);
            }
        }

        void ValidateTarget()
        {
            if (combatTarget == null)
            {
                if (OrderMode == UnitOrderMode.AttackTarget) AdvanceOrderQueueOrIdle();
                return;
            }

            if (!combatTarget.isActiveAndEnabled || combatTarget.IsDead || combatTarget.team == combatant.team || combatTarget.team == Team.Neutral)
            {
                combatTarget = null;
                path.Clear();
                if (HasOrder) PlanNavigation(Destination);
                if (OrderMode == UnitOrderMode.AttackTarget)
                {
                    AdvanceOrderQueueOrIdle();
                }

                return;
            }

            if (OrderMode == UnitOrderMode.Hold || Stance == UnitStance.StandGround)
            {
                float maxReach = GetEffectiveAttackRange(combatTarget);
                if (HorizontalDistance(transform.position, combatTarget.transform.position) > maxReach)
                {
                    combatTarget = null;
                }
            }
            else if (Stance == UnitStance.Defensive && !HasOrder &&
                     HorizontalDistance(anchorPoint, combatTarget.transform.position) > detectionRange * 0.9f)
            {
                combatTarget = null;
            }
        }

        Combatant FindBestHostile()
        {
            Vector3 origin = transform.position;
            bool stationaryOnly = OrderMode == UnitOrderMode.Hold || Stance == UnitStance.StandGround;
            float maxSearch = stationaryOnly ? attackRange
                : Stance == UnitStance.Defensive ? Mathf.Min(detectionRange, 6.5f)
                : detectionRange;

            Combatant best = null;
            float bestScore = float.MaxValue;

            grid.Query(origin, maxSearch, nearby);
            float maxDistanceSquared = maxSearch * maxSearch;
            for (int i = 0; i < nearby.Count; i++)
            {
                var unit = nearby[i];
                if (unit == null || unit.Team == Team || unit.Team == Team.Neutral || !unit.Alive) continue;
                Vector3 delta = origin - unit.transform.position;
                float squared = delta.x * delta.x + delta.z * delta.z;
                if (squared > maxDistanceSquared) continue;
                float dist = Mathf.Sqrt(squared);
                if (dist < bestScore)
                {
                    bestScore = dist;
                    best = unit.combatant;
                }
            }

            // Buildings are valid targets if within range, with slight priority preference given to nearby enemy soldiers.
            for (int i = 0; i < BuildingController.ActiveBuildings.Count; i++)
            {
                var building = BuildingController.ActiveBuildings[i];
                if (building == null || !building.isActiveAndEnabled || !building.IsAlive || building.Combatant == null) continue;
                if (building.ownerTeam == Team || building.ownerTeam == Team.Neutral) continue;

                float effectiveDist = Mathf.Max(0f, HorizontalDistance(origin, building.transform.position) - building.combatRadius);
                float buildingRange = stationaryOnly ? attackRange : maxSearch + 3f;
                if (effectiveDist > buildingRange) continue;

                float score = effectiveDist + 2.5f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = building.Combatant;
                }
            }

            return best;
        }

        void TickMovement()
        {
            Vector3 currentTargetPos = Destination;
            if (Navigation != null)
            {
                blockedFor += Time.deltaTime;
                if ((transform.position - checkpoint).sqrMagnitude > 0.3f)
                {
                    checkpoint = transform.position;
                    blockedFor = 0f;
                }

                if (blockedFor > 0.4f)
                {
                    Navigation.Plan(transform.position, currentTargetPos, path);
                    blockedFor = 0f;
                }
            }

            while (path.Count > 0 && HorizontalDistance(path.Peek(), transform.position) < 1.85f)
            {
                path.Pop();
            }

            Vector3 waypoint = path.Count > 0 ? path.Peek() : currentTargetPos;
            Vector3 offset = waypoint - transform.position;
            offset.y = 0f;

            float arrivalThreshold = moveTarget != null ? 2.4f : 0.65f;
            if (path.Count == 0 && offset.sqrMagnitude <= arrivalThreshold * arrivalThreshold)
            {
                if (OrderMode == UnitOrderMode.Patrol)
                {
                    Vector3 next = (patrolEnd - destination).sqrMagnitude < 1f ? patrolStart : patrolEnd;
                    destination = next;
                    PlanNavigation(destination);
                    return;
                }

                if (AdvanceOrderQueueOrIdle())
                {
                    return;
                }

                HasOrder = false;
                HasArrived = true;
                OrderMode = Stance == UnitStance.StandGround ? UnitOrderMode.Hold : UnitOrderMode.Idle;
                anchorPoint = transform.position;
                animatorBridge?.ReportLocomotionSpeed(0f);
                return;
            }

            MoveToward(offset, path.Count == 0);
        }

        void MoveToward(Vector3 offset, bool slowAtGoal)
        {
            float speed = moveSpeed * (HasRallyBuff ? buffSpeedMultiplier : 1f);
            if (slowAtGoal) speed *= Mathf.Clamp(offset.magnitude / 1.7f, 0.36f, 1);
            Vector3 direction = offset.normalized;
            Vector3 avoidance = ComputeSeparation();
            if (Vector3.Dot(avoidance, direction) < -0.18f)
                avoidance += Vector3.Cross(Vector3.up, direction) * 0.55f;
            Vector3 desired = (direction + Vector3.ClampMagnitude(avoidance, 0.92f)).normalized * speed;
            velocity = Vector3.MoveTowards(velocity, desired, 24 * Time.deltaTime);
            FaceDirection(velocity);
            Vector3 previous = transform.position;
            controller.SimpleMove(velocity);
            animatorBridge?.ReportLocomotionSpeed(HorizontalDistance(previous, transform.position) / Time.deltaTime);
        }

        bool AdvanceOrderQueueOrIdle()
        {
            if (orderQueue.Count > 0)
            {
                var next = orderQueue.Dequeue();
                ApplyOrder(next.point, next.mode, next.focus);
                return true;
            }

            HasOrder = false;
            OrderMode = Stance == UnitStance.StandGround ? UnitOrderMode.Hold : UnitOrderMode.Idle;
            return false;
        }

        void TickCombat()
        {
            Vector3 offset = combatTarget.transform.position - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            float effectiveRange = GetEffectiveAttackRange(combatTarget);
            if (distance > effectiveRange)
            {
                if (attacking) return;
                if (OrderMode == UnitOrderMode.Hold || Stance == UnitStance.StandGround) return;
                SetGuardState(false, false);

                if (Navigation != null && (nextChasePlan == 0 || Time.time >= nextChasePlan &&
                    ((combatTarget.transform.position - chaseGoal).sqrMagnitude > 5 || (checkpoint - transform.position).sqrMagnitude < 0.2f)))
                {
                    chaseGoal = combatTarget.transform.position;
                    checkpoint = transform.position;
                    nextChasePlan = Time.time + 0.65f;
                    PlanNavigation(chaseGoal);
                }

                while (path.Count > 0 && HorizontalDistance(path.Peek(), transform.position) < 1.85f)
                {
                    path.Pop();
                }

                Vector3 chaseDir = path.Count > 0 ? (path.Peek() - transform.position) : offset;
                chaseDir.y = 0f;
                MoveToward(chaseDir, false);
                return;
            }

            velocity = Vector3.zero;
            FaceDirection(offset);
            path.Clear();
            animatorBridge?.ReportLocomotionSpeed(0f);

            if (!attacking && Time.time >= nextAttackTime)
            {
                SetGuardState(false, false);
                StartCoroutine(AttackRoutine(combatTarget));
            }
            else if (!attacking && !isRanged && blockChance > 0f)
            {
                bool guardUp = Time.time < guardWindowUntil;
                SetGuardState(guardUp, false);
            }
        }

        float GetEffectiveAttackRange(Combatant target)
        {
            if (target == null) return attackRange;
            var building = target.GetComponent<BuildingController>();
            return building != null ? attackRange + building.combatRadius : attackRange;
        }

        IEnumerator AttackRoutine(Combatant target)
        {
            attacking = true;
            nextAttackTime = Time.time + attackCooldown;
            animatorBridge?.PlayAttack(comboIndex++, attackCooldown * 0.72f);
            yield return new WaitForSeconds(windupTime);

            if (!combatant.IsStaggered && !combatant.IsDead && target != null && target.isActiveAndEnabled && !target.IsDead && target.team != Team)
            {
                float maxHitRange = GetEffectiveAttackRange(target) + (isRanged ? 1.5f : 0.75f);
                if (HorizontalDistance(transform.position, target.transform.position) <= maxHitRange)
                {
                    if (isRanged && ProjectilePool != null)
                    {
                        LaunchArrow(target);
                    }
                    else
                    {
                        ApplyStrikeDamage(target);
                    }
                }
            }

            if (!isRanged && blockChance > 0f && Random.value <= blockChance)
            {
                guardWindowUntil = Time.time + Mathf.Max(0.25f, attackCooldown - windupTime);
            }

            yield return new WaitForSeconds(Mathf.Max(0.05f, attackCooldown - windupTime));
            attacking = false;
        }

        void LaunchArrow(Combatant target)
        {
            Vector3 origin = transform.position + Vector3.up * 1.45f + transform.forward * 0.45f;
            GameObject arrow = ProjectilePool.Rent(origin, transform.rotation);
            if (arrow == null)
            {
                ApplyStrikeDamage(target);
                return;
            }

            arrow.layer = gameObject.layer;
            float dmg = AttackDamage * (target.GetComponent<BuildingController>() != null ? structureDamageMultiplier : 1f);
            arrow.GetComponent<DefenseProjectile>()?.Launch(target, Team, dmg, projectileSpeed, ProjectilePool, combatant, 1.35f, postureDamage);
        }

        void ApplyStrikeDamage(Combatant target)
        {
            Vector3 direction = (target.transform.position - transform.position).normalized;
            Vector3 hitPoint = target.transform.position + Vector3.up;
            float dmg = AttackDamage * (target.GetComponent<BuildingController>() != null ? structureDamageMultiplier : 1f);
            DamageData damage = new DamageData(dmg, postureDamage, 0.35f, true, combatant, direction, hitPoint);
            HitResult result = target.ReceiveHit(damage);
            CombatVfxService.Play(result, hitPoint, -direction);
        }

        Vector3 ComputeSeparation()
        {
            Vector3 push = Vector3.zero;
            Vector3 pos = transform.position;
            const float radiusSqr = 1.85f * 1.85f;
            grid.Query(pos, 1.85f, nearby);
            for (int i = 0; i < nearby.Count; i++)
            {
                var other = nearby[i];
                if (other == null || other == this || !other.Alive) continue;
                Vector3 delta = pos - other.transform.position;
                delta.y = 0f;
                float sqr = delta.sqrMagnitude;
                if (sqr > 0.0001f && sqr < radiusSqr)
                {
                    push += delta * (1f / Mathf.Sqrt(sqr) - 1f / 1.85f);
                }
            }

            return push;
        }

        void SetGuardState(bool blocking, bool deflecting)
        {
            if (combatant == null) return;
            combatant.IsBlocking = blocking;
            combatant.IsDeflectActive = deflecting;
        }

        static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        void FaceDirection(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.001f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }

        void HandleDeath()
        {
            SetGuardState(false, false);
            if (!returning)
            {
                StartCoroutine(ReturnAfterDeath());
            }
        }

        IEnumerator ReturnAfterDeath()
        {
            returning = true;
            if (controller != null) controller.enabled = false;
            HasOrder = false;
            deployment?.Unregister(this);
            yield return new WaitForSeconds(deathReturnDelay);
            originPool?.Return(gameObject);
        }
    }
}
