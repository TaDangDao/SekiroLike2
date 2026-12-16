using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SekiroLike.Core
{
    // CharacterAnimatorBridge keeps prototype gameplay code decoupled from the concrete AnimatorController.
    public class CharacterAnimatorBridge : MonoBehaviour
    {
#if UNITY_EDITOR
        const string EditorHeroAvatarPath = "Assets/Model3D/Heroes/Animation/SwordAndShield/Idle_Battle_SwordAndShiled.fbx";
#endif

        public Animator animator;
        public CharacterController characterController;
        public Combatant combatant;
        public string idleState = "Idle";
        public string moveState = "Move";
        public string sprintState = "Sprint";
        public string blockState = "Block";
        public string deflectState = "Deflect";
        public string parryState = "Parry";
        public string hitState = "Hit";
        public string staggerState = "Stagger";
        public string deathState = "Death";
        public string deathblowAttackState = "DeathblowAttack";
        public string deathblowVictimState = "die_deathblow";
        public string[] attackStates = { "Attack1", "Attack2", "Attack3", "Attack4", "Attack5" };
        public float locomotionBlendTime = 0.12f;
        public float actionBlendTime = 0.06f;
        public float sprintSpeedThreshold = 5.8f;
        public float moveSpeedThreshold = 0.15f;
        public float reportedMoveSpeedTimeout = 0.18f;

        float actionLockUntil;
        string currentState;
        float reportedMoveSpeed;
        float reportedMoveSpeedTime;

        void Awake()
        {
            // Awake discovers missing references and disables root motion because movement is script-controlled.
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (characterController == null)
            {
                characterController = GetComponent<CharacterController>();
            }

            if (combatant == null)
            {
                combatant = GetComponent<Combatant>();
            }

            if (animator != null)
            {
                EnsureAnimatorAvatar();
                animator.applyRootMotion = false;
            }
        }

        void EnsureAnimatorAvatar()
        {
#if UNITY_EDITOR
            // EnsureAnimatorAvatar is editor-only; it assigns the shared humanoid Avatar when scene objects lack one.
            if (animator == null || animator.avatar != null)
            {
                return;
            }

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(EditorHeroAvatarPath);
            foreach (Object asset in assets)
            {
                if (asset is Avatar avatar)
                {
                    // The prototype characters use humanoid clips from the same Hero pack, so they need the shared Avatar to drive the skeleton.
                    animator.avatar = avatar;
                    animator.Rebind();
                    return;
                }
            }
#endif
        }

        void Update()
        {
            // Update chooses the highest-priority animation state unless an action animation is still locked.
            if (animator == null || Time.time < actionLockUntil)
            {
                return;
            }

            if (combatant != null && combatant.IsDead)
            {
                CrossFade(deathState, actionBlendTime);
                return;
            }

            if (combatant != null && combatant.IsStaggered)
            {
                CrossFade(staggerState, actionBlendTime);
                return;
            }

            if (combatant != null && combatant.IsBlocking)
            {
                CrossFade(blockState, locomotionBlendTime);
                return;
            }

            float speed = GetLocomotionSpeed();
            // The reported speed path is more reliable than CharacterController.velocity for scripted movement and lock-on.
            if (speed > sprintSpeedThreshold)
            {
                CrossFade(sprintState, locomotionBlendTime);
            }
            else if (speed > moveSpeedThreshold)
            {
                CrossFade(moveState, locomotionBlendTime);
            }
            else
            {
                CrossFade(idleState, locomotionBlendTime);
            }
        }

        public void ReportLocomotionSpeed(float speed)
        {
            // speed is supplied by movement/AI in units per second so animation can pick idle, move, or sprint reliably.
            reportedMoveSpeed = Mathf.Max(0f, speed);
            reportedMoveSpeedTime = Time.time;
        }

        float GetLocomotionSpeed()
        {
            // Recent explicit speed wins; CharacterController.velocity is the fallback for legacy actors.
            if (Time.time <= reportedMoveSpeedTime + reportedMoveSpeedTimeout)
            {
                return reportedMoveSpeed;
            }

            return characterController != null ? characterController.velocity.magnitude : 0f;
        }

        public void PlayAttack(int comboIndex, float lockDuration)
        {
            // comboIndex selects an attack state, and lockDuration prevents locomotion from overriding the action.
            // PlayAttack wraps combo indexes across the configured state list so AI can chain long attack strings.
            if (animator == null || attackStates == null || attackStates.Length == 0)
            {
                return;
            }

            int index = Mathf.Abs(comboIndex) % attackStates.Length;
            // Abs plus modulo keeps negative or oversized indexes inside the attackStates array.
            CrossFade(attackStates[index], actionBlendTime, true);
            actionLockUntil = Time.time + Mathf.Max(0.05f, lockDuration);
        }

        public void PlayActionState(string preferredState, int fallbackAttackIndex, float lockDuration)
        {
            // preferredState allows configurable deathblow/skill states; fallbackAttackIndex keeps old controllers working.
            if (animator == null)
            {
                return;
            }

            string fallback = attackStates != null && attackStates.Length > 0 ? attackStates[Mathf.Abs(fallbackAttackIndex) % attackStates.Length] : null;
            string state = HasState(preferredState) ? preferredState : fallback;
            CrossFade(state, actionBlendTime, true);
            actionLockUntil = Time.time + Mathf.Max(0.05f, lockDuration);
        }

        public void PlayStagger(float lockDuration)
        {
            // lockDuration is the minimum time the stagger clip should remain before locomotion resumes.
            CrossFade(staggerState, actionBlendTime, true);
            actionLockUntil = Time.time + Mathf.Max(0.05f, lockDuration);
        }

        public void PlayParry(float lockDuration)
        {
            // lockDuration keeps the parry response visible even if movement input continues.
            CrossFade(parryState, actionBlendTime, true);
            actionLockUntil = Time.time + Mathf.Max(0.05f, lockDuration);
        }

        public void PlayDeflect(float lockDuration)
        {
            // lockDuration keeps the deflect spark/read animation from being instantly replaced by idle.
            CrossFade(deflectState, actionBlendTime, true);
            actionLockUntil = Time.time + Mathf.Max(0.05f, lockDuration);
        }

        public void PlayHitReaction(float lockDuration)
        {
            // lockDuration gives non-lethal hit reactions enough time to read.
            CrossFade(hitState, actionBlendTime, true);
            actionLockUntil = Time.time + Mathf.Max(0.05f, lockDuration);
        }

        public void PlayDeathblowAttack(float lockDuration)
        {
            // lockDuration should match the execution sequence length in PlayerCombat.
            // The attacker uses a heavy attack clip as the prototype one-hit execution animation.
            PlayActionState(deathblowAttackState, 3, lockDuration);
        }

        public void PlayDeathblowAttack(string stateName, float lockDuration)
        {
            // stateName lets PlayerCombat override the execution animation per deathblow setup.
            PlayActionState(string.IsNullOrEmpty(stateName) ? deathblowAttackState : stateName, 3, lockDuration);
        }

        public void PlayDeathblowVictim(string stateName, float lockDuration)
        {
            // stateName lets future enemies use custom received-deathblow animations without changing combat code.
            if (animator == null)
            {
                return;
            }

            string preferred = string.IsNullOrEmpty(stateName) ? deathblowVictimState : stateName;
            string state = HasState(preferred) ? preferred : HasState("DeathblowVictim") ? "DeathblowVictim" : deathState;
            CrossFade(state, actionBlendTime, true);
            actionLockUntil = Time.time + Mathf.Max(0.05f, lockDuration);
        }

        bool HasState(string stateName)
        {
            // HasState prevents missing-state crossfade errors when an older controller lacks a newer skill state.
            return animator != null && !string.IsNullOrEmpty(stateName) && animator.HasState(0, Animator.StringToHash(stateName));
        }

        public void PlayDeathblowVictim(float lockDuration)
        {
            // lockDuration keeps the victim in the received execution animation until the deathblow finishes.
            // The victim uses the death clip as the prototype one-hit received animation.
            PlayDeathblowVictim(deathblowVictimState, lockDuration);
        }

        void CrossFade(string stateName, float blendTime, bool force = false)
        {
            // stateName is the Animator state to play; blendTime is the fixed crossfade duration in seconds.
            if (string.IsNullOrEmpty(stateName) || (!force && currentState == stateName))
            {
                return;
            }

            currentState = stateName;
            animator.CrossFadeInFixedTime(stateName, blendTime);
        }
    }
}
