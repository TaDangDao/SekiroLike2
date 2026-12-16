using System.Collections;
using UnityEngine;

namespace SekiroLike.Core
{
    // Combatant combines health, posture, team, and defensive state for player and enemies.
    [RequireComponent(typeof(HealthComponent))]
    [RequireComponent(typeof(PostureComponent))]
    public class Combatant : MonoBehaviour
    {
        public Team team = Team.Neutral;
        public bool deathOnPostureBreak;
        public float defaultStaggerDuration = 1.2f;
        public float blockPostureMultiplier = 0.45f;
        public float deflectPostureMultiplier = 0.85f;
        public float parryPostureMultiplier = 1.7f;
        public float playerPostureBreakStunDuration = 2f;
        public float deathblowVulnerableDuration = 7f;
        [Range(0f, 1f)] public float defendedPushbackChance = 0.5f;
        public float defendedPushbackDistance = 1.15f;
        public float defendedPushbackDuration = 0.18f;

        public HealthComponent Health { get; private set; }
        public PostureComponent Posture { get; private set; }
        public bool IsBlocking { get; set; }
        public bool IsParryActive { get; set; }
        public bool IsDeflectActive { get; set; }
        public bool ActionLocked { get; set; }
        public bool IsInvulnerable { get; private set; }
        public bool IsStaggered { get; private set; }
        public bool IsDeathblowVulnerable { get; private set; }
        public float BreakUntil { get; private set; }
        public bool IsDead => Health != null && Health.IsDead;

        CharacterAnimatorBridge animatorBridge;
        Coroutine staggerRoutine;
        Coroutine deathblowVulnerableRoutine;
        Coroutine defendedPushbackRoutine;
        bool staggerWillResetPosture;

        void Awake()
        {
            // Awake caches required components once so ReceiveHit and state handlers can run without lookup churn.
            Health = GetComponent<HealthComponent>();
            Posture = GetComponent<PostureComponent>();
            animatorBridge = GetComponent<CharacterAnimatorBridge>();
        }

        void OnEnable()
        {
            // OnEnable connects health/posture events each time the actor becomes active.
            // Event subscriptions let the combatant react when health or posture reaches a terminal state.
            if (Health != null)
            {
                Health.OnDeath += HandleDeath;
            }

            if (Posture != null)
            {
                Posture.OnPostureBroken += HandlePostureBroken;
            }
        }

        void OnDisable()
        {
            // OnDisable mirrors OnEnable so disabled or pooled actors do not receive stale callbacks.
            // Unsubscribing avoids callbacks from pooled or disabled combatants.
            if (Health != null)
            {
                Health.OnDeath -= HandleDeath;
            }

            if (Posture != null)
            {
                Posture.OnPostureBroken -= HandlePostureBroken;
            }
        }

        public HitResult ReceiveHit(DamageData data)
        {
            // data contains damage amounts, owner team, hit direction, and whether guard rules can apply.
            // ReceiveHit centralizes team checks, parry, deflect, block, health damage, and posture damage.
            if (IsDead || IsDeathblowVulnerable || data.owner == this || (data.owner != null && data.owner.team == team))
            {
                return HitResult.None;
            }

            if (data.isPierceAttack && TryResolvePierceCounter(data.owner))
            {
                return HitResult.Parried;
            }

            if (IsInvulnerable)
            {
                return HitResult.None;
            }

            if (!data.bypassGuard && IsParryActive && data.canBeParried)
            {
                if (data.owner != null && data.owner.Posture != null)
                {
                    // Perfect parry sends amplified posture damage back to the attacker.
                    data.owner.Posture.AddPostureDamage(data.postureDamage * parryPostureMultiplier);
                    // A parry which breaks posture must keep the longer break stun.
                    if (!data.owner.IsStaggered) data.owner.TriggerStagger(data.staggerDuration * 0.5f);
                    data.owner.GetComponent<CharacterAnimatorBridge>()?.PlayStagger(data.staggerDuration * 0.35f);
                }

                TryPushBackDefendedAttacker(data.owner);
                animatorBridge?.PlayParry(0.28f);
                Debug.Log($"{name} parried {data.owner?.name ?? "an attack"}.");
                return HitResult.Parried;
            }

            if (!data.bypassGuard && IsDeflectActive && data.canBeParried && IsAttackInFront(data.direction))
            {
                if (data.owner != null && data.owner.Posture != null)
                {
                    // Deflect is safer than blocking but weaker than perfect parry, so it uses its own multiplier.
                    data.owner.Posture.AddPostureDamage(data.postureDamage * deflectPostureMultiplier);
                }

                TryPushBackDefendedAttacker(data.owner);
                animatorBridge?.PlayDeflect(0.22f);
                Debug.Log($"{name} deflected {data.owner?.name ?? "an attack"}.");
                return HitResult.Deflected;
            }

            if (!data.bypassGuard && IsBlocking && IsAttackInFront(data.direction))
            {
                // Blocking protects health but converts part of the incoming pressure into defender posture damage.
                Posture.AddPostureDamage(data.postureDamage * blockPostureMultiplier);
                TryPushBackDefendedAttacker(data.owner);
                animatorBridge?.PlayDeflect(0.16f);
                return HitResult.Blocked;
            }

            Health.TakeDamage(data.healthDamage);
            Posture.AddPostureDamage(data.postureDamage);
            animatorBridge?.PlayHitReaction(0.2f);
            return Health.IsDead ? HitResult.Killed : HitResult.Hit;
        }

        public void TriggerStagger(float duration, bool resetPostureOnRecover = false)
        {
            // duration is the lock time; resetPostureOnRecover should only be true for real posture-break recovery.
            // TriggerStagger locks actions for a short window; only true posture-break recovery resets the bar.
            if (IsDead || IsDeathblowVulnerable)
            {
                return;
            }

            if (staggerRoutine != null)
            {
                StopCoroutine(staggerRoutine);
            }

            resetPostureOnRecover |= staggerWillResetPosture;
            // Once a posture-break stagger requests a reset, later light staggers cannot downgrade that recovery.
            staggerWillResetPosture = resetPostureOnRecover;
            staggerRoutine = StartCoroutine(StaggerRoutine(Mathf.Max(0.05f, duration), resetPostureOnRecover));
        }

        public bool CanBeDeathblownBy(Combatant attacker)
        {
            // attacker must be an opposing living combatant while this target is in the deathblow-vulnerable state.
            // Deathblow execution is only valid across teams while the target is in the posture-break threshold state.
            return attacker != null && attacker != this && IsDeathblowVulnerable && !IsDead && attacker.team != team;
        }

        public void BeginDeathblowExecution()
        {
            // BeginDeathblowExecution is called on the victim at the start of the one-hit execution.
            // The victim stays locked and invulnerable so outside attacks cannot interrupt the one-hit animation.
            if (deathblowVulnerableRoutine != null)
            {
                StopCoroutine(deathblowVulnerableRoutine);
                deathblowVulnerableRoutine = null;
            }

            IsDeathblowVulnerable = false;
            IsStaggered = true;
            ActionLocked = true;
            SetInvulnerable(true);
        }

        public void CompleteDeathblow()
        {
            // CompleteDeathblow finishes the cinematic by removing invulnerability and killing the victim.
            // Completing a deathblow kills this combatant after the victim animation has had time to play.
            if (IsDead)
            {
                return;
            }

            SetInvulnerable(false);
            Health.Kill();
        }

        public void CompleteBreakStrike(float damage)
        {
            if (IsDead || !IsStaggered || !IsInvulnerable) return;
            SetInvulnerable(false);
            IsStaggered = ActionLocked = false;
            Posture.ResetPosture();
            Health.TakeDamage(damage);
        }

        public void SetInvulnerable(bool value)
        {
            // value turns damage immunity on or off for cinematic or scripted protected windows.
            // Invulnerability is used for cinematic executions and other scripted protected windows.
            IsInvulnerable = value;
        }

        public void ResetCombatState()
        {
            if (staggerRoutine != null)
            {
                StopCoroutine(staggerRoutine);
                staggerRoutine = null;
            }

            if (deathblowVulnerableRoutine != null)
            {
                StopCoroutine(deathblowVulnerableRoutine);
                deathblowVulnerableRoutine = null;
            }

            if (defendedPushbackRoutine != null)
            {
                StopCoroutine(defendedPushbackRoutine);
                defendedPushbackRoutine = null;
            }

            IsBlocking = false;
            IsParryActive = false;
            IsDeflectActive = false;
            IsStaggered = false;
            IsDeathblowVulnerable = false;
            IsInvulnerable = false;
            ActionLocked = false;
            staggerWillResetPosture = false;
            Health?.ResetHealth();
            Posture?.ResetPosture();
        }

        bool IsAttackInFront(Vector3 attackDirection)
        {
            // attackDirection points from attacker to defender; dot product checks if it arrives inside the front arc.
            // Defensive states only work against attacks arriving from the front arc.
            if (attackDirection.sqrMagnitude < 0.01f)
            {
                return true;
            }

            return Vector3.Dot(transform.forward, -attackDirection.normalized) > 0.1f;
        }

        void HandlePostureBroken()
        {
            // HandlePostureBroken routes enemies to deathblow threshold and the player to a recoverable stun.
            // Enemies enter a deathblow threshold; the player staggers and recovers after a fixed delay.
            if (IsDead) return;
            if (deathOnPostureBreak && team != Team.Player)
            {
                EnterDeathblowVulnerable();
                return;
            }

            TriggerStagger(playerPostureBreakStunDuration, true);
        }

        void TryPushBackDefendedAttacker(Combatant attacker)
        {
            // attacker is the combatant whose strike was defended; only player defense can trigger pushback.
            // Only successful player defense can push enemies back, matching the intended Sekiro-like pressure loop.
            if (team != Team.Player || attacker == null || attacker == this)
            {
                return;
            }

            attacker.TryStartDefendedPushback(transform);
        }

        bool TryResolvePierceCounter(Combatant attacker)
        {
            // attacker is forwarded to any local counter responder; the first successful responder consumes the hit.
            // Uses direct interface lookup instead of iterating all MonoBehaviours.
            IPierceCounterResponder[] responders = GetComponents<IPierceCounterResponder>();
            foreach (IPierceCounterResponder responder in responders)
            {
                if (responder.TryResolvePierceCounter(attacker))
                {
                    return true;
                }
            }

            return false;
        }

        void TryStartDefendedPushback(Transform defender)
        {
            // defender is used as the origin to push away from; Random.value applies each enemy's resistance chance.
            // The attacker owns its pushback motion so normal enemies and bosses can use different resistance chances.
            if (defender == null || IsDead || IsDeathblowVulnerable || Random.value > Mathf.Clamp01(defendedPushbackChance))
            {
                return;
            }

            if (defendedPushbackRoutine != null)
            {
                StopCoroutine(defendedPushbackRoutine);
            }

            animatorBridge?.PlayHitReaction(defendedPushbackDuration);
            defendedPushbackRoutine = StartCoroutine(DefendedPushbackRoutine(defender));
        }

        void HandleDeath()
        {
            // HandleDeath clears combat flags so dead actors cannot keep blocking, parrying, or staying invulnerable.
            // Death cancels defensive windows and prevents new actions from starting.
            IsBlocking = false;
            IsParryActive = false;
            IsDeflectActive = false;
            IsDeathblowVulnerable = false;
            IsInvulnerable = false;
            ActionLocked = true;
            staggerWillResetPosture = false;
        }

        void EnterDeathblowVulnerable()
        {
            // EnterDeathblowVulnerable is called when enemy posture fills and opens the execution window.
            // The threshold state freezes the enemy and waits for the player to perform the one-hit execution.
            if (staggerRoutine != null)
            {
                StopCoroutine(staggerRoutine);
                staggerRoutine = null;
                staggerWillResetPosture = false;
            }

            if (deathblowVulnerableRoutine != null)
            {
                StopCoroutine(deathblowVulnerableRoutine);
            }

            IsBlocking = false;
            IsParryActive = false;
            IsDeflectActive = false;
            IsStaggered = true;
            IsDeathblowVulnerable = true;
            BreakUntil = Time.time + deathblowVulnerableDuration;
            ActionLocked = true;
            animatorBridge?.PlayStagger(0.35f);
            deathblowVulnerableRoutine = StartCoroutine(DeathblowVulnerableRoutine());
        }

        IEnumerator DeathblowVulnerableRoutine()
        {
            // This timer gives the player deathblowVulnerableDuration seconds to execute before posture resets.
            // If the player misses the execution window, posture resets and the enemy returns to combat.
            yield return new WaitForSeconds(deathblowVulnerableDuration);
            if (IsDead)
            {
                yield break;
            }

            IsDeathblowVulnerable = false;
            IsStaggered = false;
            ActionLocked = false;
            Posture.ResetPosture();
            deathblowVulnerableRoutine = null;
        }

        IEnumerator DefendedPushbackRoutine(Transform defender)
        {
            // defender is the player transform; the enemy moves away over defendedPushbackDuration seconds.
            // A short controller move sells guard impact without teleporting through the combat space.
            CharacterController characterController = GetComponent<CharacterController>();
            float duration = Mathf.Max(0.01f, defendedPushbackDuration);
            float speed = Mathf.Max(0f, defendedPushbackDistance) / duration;
            // speed = distance / duration gives a predictable final push distance independent of frame rate.
            float elapsed = 0f;

            while (elapsed < duration && defender != null && !IsDead && !IsDeathblowVulnerable)
            {
                Vector3 direction = transform.position - defender.position;
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.001f)
                {
                    direction = -transform.forward;
                }

                Vector3 motion = direction.normalized * speed * Time.deltaTime;
                // Multiplying by deltaTime converts speed in units/second into this frame's movement.
                if (characterController != null && characterController.enabled)
                {
                    characterController.Move(motion);
                }
                else
                {
                    transform.position += motion;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            defendedPushbackRoutine = null;
        }

        IEnumerator StaggerRoutine(float duration, bool resetPostureOnRecover)
        {
            // duration controls action lock time; resetPostureOnRecover decides whether posture clears afterward.
            // The stagger coroutine owns the temporary action lock caused by posture break or parry.
            IsStaggered = true;
            ActionLocked = true;
            yield return new WaitForSeconds(duration);
            if (IsDead || IsDeathblowVulnerable)
            {
                staggerWillResetPosture = false;
                staggerRoutine = null;
                yield break;
            }

            IsStaggered = false;
            ActionLocked = false;
            if (resetPostureOnRecover)
            {
                Posture.ResetPosture();
            }

            staggerWillResetPosture = false;
            staggerRoutine = null;
        }
    }
}
