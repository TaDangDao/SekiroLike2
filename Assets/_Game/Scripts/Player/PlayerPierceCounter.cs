using System.Collections;
using SekiroLike.Core;
using SekiroLike.UI;
using UnityEngine;

namespace SekiroLike.Player
{
    // PlayerPierceCounter implements a Mikiri-style answer to pierce attacks using forward plus jump timing.
    [RequireComponent(typeof(PlayerInputHandler))]
    [RequireComponent(typeof(Combatant))]
    public class PlayerPierceCounter : MonoBehaviour, IPierceCounterResponder
    {
        public float counterWindow = 0.34f;
        public float recoveryTime = 0.24f;
        public float postureDamage = 62f;
        public float staggerDuration = 0.45f;
        public float counterRange = 3.4f;
        public float maxCounterAngle = 78f;
        public float forwardInputThreshold = 0.55f;
        public string counterAnimationState = "SkillIchimonjiDouble";

        PlayerInputHandler input;
        Combatant combatant;
        CharacterAnimatorBridge animatorBridge;
        Coroutine counterRoutine;
        bool counterActive;
        bool counterResolved;

        public bool ShouldReserveJumpForCounter => IsCounterInputPressed() && HasNearbyPierceWarning();

        void Awake()
        {
            // Awake caches player combat dependencies used by input timing and incoming pierce resolution.
            input = GetComponent<PlayerInputHandler>();
            combatant = GetComponent<Combatant>();
            animatorBridge = GetComponent<CharacterAnimatorBridge>();
        }

        void Update()
        {
            if (combatant.IsDead || combatant.IsStaggered || counterActive || combatant.ActionLocked || combatant.IsInvulnerable)
            {
                return;
            }

            if (ShouldReserveJumpForCounter)
            {
                if (counterRoutine != null)
                {
                    StopCoroutine(counterRoutine);
                }

                counterRoutine = StartCoroutine(CounterWindowRoutine());
            }
        }

        public bool TryResolvePierceCounter(Combatant attacker)
        {
            // attacker is checked for team, distance, and angle before posture damage is applied.
            if (!counterActive || counterResolved || attacker == null || attacker == combatant || attacker.team == combatant.team)
            {
                return false;
            }

            Vector3 toAttacker = attacker.transform.position - transform.position;
            toAttacker.y = 0f;
            float distance = toAttacker.magnitude;
            if (distance > counterRange)
            {
                return false;
            }

            if (toAttacker.sqrMagnitude > 0.01f)
            {
                float angle = Vector3.Angle(transform.forward, toAttacker.normalized);
                if (angle > maxCounterAngle)
                {
                    return false;
                }

                transform.rotation = Quaternion.LookRotation(toAttacker.normalized, Vector3.up);
            }

            counterResolved = true;
            attacker.Posture?.AddPostureDamage(postureDamage);
            attacker.TriggerStagger(staggerDuration);
            attacker.GetComponent<CharacterAnimatorBridge>()?.PlayStagger(staggerDuration * 0.75f);
            animatorBridge?.PlayDeflect(Mathf.Max(0.18f, recoveryTime));
            Debug.Log($"{name} countered pierce attack from {attacker.name}.");
            return true;
        }

        IEnumerator CounterWindowRoutine()
        {
            // The routine grants immunity during the active counter and short recovery, then restores normal control.
            counterActive = true;
            counterResolved = false;
            combatant.ActionLocked = true;
            combatant.SetInvulnerable(true);
            combatant.IsBlocking = false;
            combatant.IsParryActive = false;
            combatant.IsDeflectActive = false;
            animatorBridge?.PlayActionState(counterAnimationState, 1, counterWindow + recoveryTime);

            yield return new WaitForSeconds(Mathf.Max(0.05f, counterWindow));
            counterActive = false;
            yield return new WaitForSeconds(Mathf.Max(0.01f, recoveryTime));

            combatant.SetInvulnerable(false);
            combatant.ActionLocked = false;
            counterResolved = false;
            counterRoutine = null;
        }

        bool IsCounterInputPressed()
        {
            // The counter input is forward plus jump; forwardInputThreshold prevents accidental neutral jumps.
            return input.JumpPressed && input.Move.y >= forwardInputThreshold;
        }

        bool HasNearbyPierceWarning()
        {
            // A nearby warning reserves Space for counter so normal forward jumps still work outside thrust threats.
            float maxDistance = Mathf.Max(counterRange + 2f, 6f);
            float maxDistanceSqr = maxDistance * maxDistance;
            var warnings = PierceAttackWarningUI.Active;
            for (int i = 0; i < warnings.Count; i++)
            {
                var warning = warnings[i];
                if (warning != null && warning.IsActive && (warning.transform.position - transform.position).sqrMagnitude <= maxDistanceSqr)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
