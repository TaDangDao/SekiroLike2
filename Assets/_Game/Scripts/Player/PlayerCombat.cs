using System.Collections;
using SekiroLike.Combat;
using SekiroLike.Core;
using SekiroLike.Inventory;
using SekiroLike.Skills;
using SekiroLike.Weapons;
using UnityEngine;

namespace SekiroLike.Player
{
    // PlayerCombat provides placeholder attack timing, combo steps, block, and parry windows.
    [RequireComponent(typeof(PlayerInputHandler))]
    [RequireComponent(typeof(Combatant))]
    public partial class PlayerCombat : MonoBehaviour
    {
        readonly ColliderQuery targets = new ColliderQuery();
        public Hitbox meleeHitbox;
        public float attackHealthDamage = 16f;
        public float attackPostureDamage = 24f;
        public float attackStaggerDuration = 0.65f;
        public float windupTime = 0.12f;
        public float activeTime = 0.16f;
        public float recoveryTime = 0.28f;
        public float comboDamageBonus = 4f;
        public float comboResetTime = 0.85f;
        public float parryWindow = 0.12f;
        public float deflectWindow = 0.32f;
        public float deathblowRange = 2.7f;
        public float deathblowMaxAngle = 95f;
        public float deathblowExecutionDistance = 0.85f;
        public float deathblowApproachSpeed = 9.5f;
        public float deathblowApproachMaxTime = 0.45f;
        public float deathblowDuration = 1.15f;
        public float deathblowKillTime = 0.72f;
        public string deathblowAttackAnimationState = "DeathblowAttack";
        public string deathblowVictimAnimationState = "die_deathblow";
        public LayerMask deathblowMask = ~0;

        PlayerInputHandler input;
        Combatant combatant;
        CharacterAnimatorBridge animatorBridge;
        PlayerMovement movement;
        PlayerSpecialDefense specialDefense;
        PlayerInventory inventory;
        PlayerSkillTree skillTree;
        PlayerWeaponController weaponController;
        bool attacking;
        bool comboQueued;
        int comboIndex;
        float lastAttackTime = -99f;
        float nextCombatArtTime;
        Coroutine parryRoutine;
        float bufferedAttack = -1;
        public float ArtCooldown => Mathf.Max(0, nextCombatArtTime - Time.time);

        void Awake()
        {
            // Awake resolves every component that participates in attacks, defense, movement checks, and special counters.
            // Caches combat dependencies and assigns hitbox ownership.
            input = GetComponent<PlayerInputHandler>();
            combatant = GetComponent<Combatant>();
            animatorBridge = GetComponent<CharacterAnimatorBridge>();
            movement = GetComponent<PlayerMovement>();
            specialDefense = GetComponent<PlayerSpecialDefense>();
            inventory = GetComponent<PlayerInventory>() ?? gameObject.AddComponent<PlayerInventory>();
            skillTree = GetComponent<PlayerSkillTree>() ?? gameObject.AddComponent<PlayerSkillTree>();
            weaponController = GetComponent<PlayerWeaponController>() ?? gameObject.AddComponent<PlayerWeaponController>();

            if (meleeHitbox != null)
            {
                meleeHitbox.owner = combatant;
            }
        }

        void Update()
        {
            if (PerformingBreakStrike || HandleBreakInput()) return;
            // Update is the input decision layer; it does not apply damage directly, it starts timed routines.
            // Update converts one-frame input into defensive windows, special counters, and combo attacks.
            if (input.AttackPressed) bufferedAttack = Time.time + .15f;
            if (reflexRunning || Time.time < counterRecoveryUntil) return;
            if (combatant.IsDead || combatant.IsStaggered || (movement != null && movement.Dodging))
            {
                combatant.IsBlocking = false;
                combatant.IsParryActive = false;
                combatant.IsDeflectActive = false;
                return;
            }

            if (input.AttackPressed && specialDefense != null && specialDefense.TryLightningReversal(movement != null && movement.IsAirborne))
            {
                bufferedAttack = -1;
                return;
            }

            if (!attacking && !combatant.ActionLocked && TryDuelCounter()) return;
            HandleInventorySkillAndWeaponShortcuts();
            combatant.IsBlocking = input.BlockHeld && !attacking;

            if (input.BlockPressed && !attacking)
            {
                StartParryWindow();
            }

            if (input.CombatArtPressed && !attacking && !combatant.IsBlocking && TryStartCombatArt())
            {
                return;
            }

            if (Time.time <= bufferedAttack && !attacking && !combatant.IsBlocking)
            {
                bufferedAttack = -1;
                if (TryStartDeathblow())
                {
                    return;
                }

                StartCoroutine(ComboRoutine());
            }
            else if (input.AttackPressed && attacking)
            {
                bufferedAttack = -1;
                comboQueued = true;
            }
        }

        void HandleInventorySkillAndWeaponShortcuts()
        {
            // This prototype shortcut layer lets inventory, skill tree, and weapon systems be tested before final menus exist.
            if (input.NextItemPressed)
            {
                inventory?.SelectNext(1);
            }

            if (input.UseItemPressed)
            {
                inventory?.UseSelectedItem();
            }

            if (input.UnlockSkillPressed)
            {
                skillTree?.UnlockNextAffordable();
            }

            if (input.CycleSkillPressed)
            {
                skillTree?.CycleEquippedSkill();
            }

            if (input.CycleWeaponPressed)
            {
                weaponController?.EquipNextWeapon();
            }
        }

        void StartParryWindow()
        {
            // StartParryWindow restarts timing so repeated block taps create fresh perfect-parry windows.
            // Starting a new parry refreshes the perfect parry and longer deflect window.
            if (parryRoutine != null)
            {
                StopCoroutine(parryRoutine);
            }

            parryRoutine = StartCoroutine(ParryRoutine());
        }

        IEnumerator ParryRoutine()
        {
            // parryWindow is the strict perfect-parry time; deflectWindow is the total defensive reaction window.
            // The first slice is a perfect parry; the remaining time is a weaker deflect window.
            combatant.IsParryActive = true;
            combatant.IsDeflectActive = true;
            yield return new WaitForSeconds(parryWindow);
            combatant.IsParryActive = false;

            float remainingDeflectTime = Mathf.Max(0f, deflectWindow - parryWindow);
            // Mathf.Max prevents negative wait times if tuning makes parryWindow longer than deflectWindow.
            yield return new WaitForSeconds(remainingDeflectTime);
            combatant.IsDeflectActive = false;
        }

        IEnumerator ComboRoutine()
        {
            // ComboRoutine owns attack timing: windup before damage, active hitbox time, and recovery before chaining.
            // ComboRoutine plays chained attacks when the player presses attack during recovery.
            attacking = true;
            combatant.ActionLocked = true;

            if (Time.time > lastAttackTime + comboResetTime)
            {
                comboIndex = 0;
            }

            bool continueCombo = true;
            while (continueCombo && !combatant.IsDead && !combatant.IsStaggered)
            {
                comboQueued = false;
                int currentStep = comboIndex % 3;
                float speedMultiplier = weaponController != null ? weaponController.AttackSpeedMultiplier : 1f;
                float totalAttackTime = (windupTime + activeTime + recoveryTime) / speedMultiplier;
                // Modulo loops the prototype combo through three attack animations.
                animatorBridge?.PlayAttack(currentStep, totalAttackTime);

                yield return new WaitForSeconds(windupTime / speedMultiplier);

                if (combatant.IsDead || combatant.IsStaggered) break;
                if (meleeHitbox != null)
                {
                    float bonus = currentStep * comboDamageBonus;
                    // Later combo steps add a small damage/posture bonus to reward continuing the chain.
                    float healthMultiplier = weaponController != null ? weaponController.HealthDamageMultiplier : 1f;
                    float postureMultiplier = weaponController != null ? weaponController.PostureDamageMultiplier : 1f;
                    meleeHitbox.SetDamage((attackHealthDamage + bonus) * healthMultiplier, (attackPostureDamage + bonus) * postureMultiplier, attackStaggerDuration, true);
                    meleeHitbox.EnableFor(activeTime / speedMultiplier);
                }

                yield return new WaitForSeconds(activeTime / speedMultiplier);

                float recoveryElapsed = 0f;
                float scaledRecovery = recoveryTime / speedMultiplier;
                while (recoveryElapsed < scaledRecovery)
                {
                    if (recoveryElapsed >= scaledRecovery * 0.35f && input.BlockHeld)
                    {
                        comboQueued = false;
                        combatant.IsBlocking = true;
                        StartParryWindow();
                        break;
                    }
                    recoveryElapsed += Time.deltaTime;
                    yield return null;
                }

                lastAttackTime = Time.time;
                comboIndex = (comboIndex + 1) % 3;
                continueCombo = comboQueued && !(enemy && enemy.IsDeathblowVulnerable);
            }

            combatant.ActionLocked = false;
            attacking = false;
            comboQueued = false;
        }

        bool TryStartCombatArt()
        {
            // TryStartCombatArt starts the currently equipped skill if it is unlocked, compatible, and off cooldown.
            if (skillTree == null || Time.time < nextCombatArtTime)
            {
                return false;
            }

            SkillDefinition skill = skillTree.GetEquippedSkill();
            WeaponCategory currentCategory = weaponController != null ? weaponController.CurrentCategory : WeaponCategory.Sword;
            if (!skillTree.IsSkillAllowedForWeapon(skill, currentCategory))
            {
                return false;
            }

            StartCoroutine(CombatArtRoutine(skill));
            return true;
        }

        IEnumerator CombatArtRoutine(SkillDefinition skill)
        {
            // CombatArtRoutine executes a Sekiro-like combat art using skill timing and damage multipliers.
            attacking = true;
            comboQueued = false;
            combatant.ActionLocked = true;
            nextCombatArtTime = Time.time + skill.cooldown;

            animatorBridge?.PlayActionState(skill.animationState, skill.fallbackAttackIndex, skill.TotalDuration);
            yield return new WaitForSeconds(skill.windupTime);

            int hitCount = Mathf.Max(1, skill.hitCount);
            for (int hit = 0; hit < hitCount; hit++)
            {
                if (meleeHitbox != null)
                {
                    float weaponHealth = weaponController != null ? weaponController.HealthDamageMultiplier : 1f;
                    float weaponPosture = weaponController != null ? weaponController.PostureDamageMultiplier : 1f;
                    meleeHitbox.SetDamage(attackHealthDamage * skill.healthDamageMultiplier * weaponHealth, attackPostureDamage * skill.postureDamageMultiplier * weaponPosture, attackStaggerDuration * skill.staggerMultiplier, true);
                    meleeHitbox.EnableFor(skill.activeTime);
                }

                yield return new WaitForSeconds(skill.activeTime);
                if (hit < hitCount - 1)
                {
                    yield return new WaitForSeconds(skill.hitInterval);
                }
            }

            yield return new WaitForSeconds(skill.recoveryTime);
            combatant.ActionLocked = false;
            attacking = false;
        }

        bool TryStartDeathblow()
        {
            if (opponent) return false; // Duel damage and input belong to the selected commander.
            // Returns true when a valid posture-broken target is found and the execution coroutine starts.
            // Deathblow has priority over normal attacks when a posture-broken enemy is close enough.
            Combatant target = FindDeathblowTarget();
            if (target == null)
            {
                return false;
            }

            StartCoroutine(DeathblowRoutine(target));
            return true;
        }

        Combatant FindDeathblowTarget()
        {
            // Finds the closest valid execution target using range, team, posture state, and facing angle.
            // Candidate search uses nearby colliders so it works with current prototype hurtboxes and model children.
            var hits = targets.Sphere(transform.position, deathblowRange, deathblowMask);
            Combatant best = null;
            float bestScore = float.MaxValue;

            foreach (Collider hit in hits)
            {
                Combatant candidate = hit.GetComponentInParent<Combatant>();
                if (candidate == null || !candidate.CanBeDeathblownBy(combatant))
                {
                    continue;
                }

                Vector3 toCandidate = candidate.transform.position - transform.position;
                toCandidate.y = 0f;
                if (toCandidate.sqrMagnitude < 0.01f)
                {
                    toCandidate = transform.forward;
                }

                float angle = Vector3.Angle(transform.forward, toCandidate);
                if (angle > deathblowMaxAngle)
                {
                    continue;
                }

                float score = toCandidate.magnitude + angle * 0.02f;
                // The score prefers nearby targets, with a light penalty for targets farther off the player's facing.
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        IEnumerator DeathblowRoutine(Combatant target)
        {
            // target is the posture-broken victim; both actors become protected until the kill timing is reached.
            // DeathblowRoutine locks the victim, moves the player into execution range, then plays the kill animations.
            attacking = true;
            comboQueued = false;
            combatant.ActionLocked = true;
            combatant.SetInvulnerable(true);
            target.BeginDeathblowExecution();
            movement?.SetExternalControl(true);

            CharacterAnimatorBridge victimAnimator = target.GetComponent<CharacterAnimatorBridge>();
            yield return ApproachDeathblowTarget(target);

            if (target == null || target.IsDead)
            {
                combatant.SetInvulnerable(false);
                combatant.ActionLocked = false;
                movement?.SetExternalControl(false);
                attacking = false;
                yield break;
            }

            FaceTarget(target.transform);
            FaceVictimTowardPlayer(target.transform);
            animatorBridge?.PlayDeathblowAttack(deathblowAttackAnimationState, deathblowDuration);
            victimAnimator?.PlayDeathblowVictim(deathblowVictimAnimationState, deathblowDuration);

            float elapsed = 0f;
            bool killed = false;
            while (elapsed < deathblowDuration)
            {
                elapsed += Time.deltaTime;
                FaceTarget(target.transform);

                if (!killed && elapsed >= deathblowKillTime)
                {
                    // deathblowKillTime lets the victim die on the impact beat instead of at animation start.
                    CompleteDeathblowWithVfx(target);
                    killed = true;
                }

                yield return null;
            }

            if (!killed)
            {
                CompleteDeathblowWithVfx(target);
            }

            combatant.SetInvulnerable(false);
            combatant.ActionLocked = false;
            movement?.SetExternalControl(false);
            attacking = false;
        }

        void CompleteDeathblowWithVfx(Combatant target)
        {
            // The pooled deathblow burst lands on the same animation beat that resolves the execution kill.
            Vector3 direction = target.transform.position - transform.position;
            CombatVfxService.Play(HitResult.Killed, target.transform.position + Vector3.up, -direction.normalized);
            target.CompleteDeathblow();
        }

        IEnumerator ApproachDeathblowTarget(Combatant target)
        {
            // target stays locked while the player is moved to a readable execution distance before animation starts.
            if (target == null)
            {
                yield break;
            }

            float elapsed = 0f;
            float stopDistance = Mathf.Max(0.15f, deathblowExecutionDistance);
            float approachSpeed = Mathf.Max(0.1f, deathblowApproachSpeed);
            float maxTime = Mathf.Max(0.02f, deathblowApproachMaxTime);

            while (target != null && !target.IsDead && elapsed < maxTime)
            {
                Vector3 toTarget = target.transform.position - transform.position;
                toTarget.y = 0f;
                float distance = toTarget.magnitude;
                if (distance <= stopDistance)
                {
                    break;
                }

                Vector3 direction = toTarget.normalized;
                float moveDistance = Mathf.Min(distance - stopDistance, approachSpeed * Time.deltaTime);
                Vector3 delta = direction * moveDistance;
                // MoveExternal keeps CharacterController collision active while normal input is paused.
                if (movement != null)
                {
                    movement.MoveExternal(delta);
                }
                else
                {
                    transform.position += delta;
                }

                animatorBridge?.ReportLocomotionSpeed(approachSpeed);
                FaceTarget(target.transform);
                elapsed += Time.deltaTime;
                yield return null;
            }

            animatorBridge?.ReportLocomotionSpeed(0f);
        }

        void FaceTarget(Transform target)
        {
            // target is the transform the player should face during the cinematic execution.
            // During a deathblow the player is turned toward the victim so the execution reads clearly.
            if (target == null)
            {
                return;
            }

            Vector3 direction = target.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.01f)
            {
                return;
            }

            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }

        void FaceVictimTowardPlayer(Transform victim)
        {
            // victim is rotated toward the player right before the received deathblow animation starts.
            if (victim == null)
            {
                return;
            }

            Vector3 direction = transform.position - victim.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.01f)
            {
                return;
            }

            victim.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }
    }
}
