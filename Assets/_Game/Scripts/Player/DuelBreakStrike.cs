using System.Collections;
using SekiroLike.CameraSystem;
using SekiroLike.Combat;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Player
{
    public partial class PlayerCombat
    {
        public const float BreakRange=4.5f;
        public bool PerformingBreakStrike { get; private set; }
        public bool InBreakRange => enemy && (enemy.transform.position-transform.position).sqrMagnitude<=BreakRange*BreakRange;
        float breakRequest=-1;
        ThirdPersonCamera strikeCamera;

        // A held button or a combo queued before the break cannot trigger the cinematic.
        bool HandleBreakInput()
        {
            if(!enemy || !enemy.IsDeathblowVulnerable)
            {
                breakRequest=-1;
                return false;
            }
            bufferedAttack=-1;
            comboQueued=false;
            if(input.AttackPressed && InBreakRange && !input.BlockHeld) breakRequest=Time.time+.55f;
            if(Time.time<breakRequest && !combatant.IsDead && !combatant.IsStaggered && !combatant.ActionLocked &&
               !attacking && !reflexRunning && !movement.Dodging && !movement.IsAirborne && InBreakRange)
            {
                StartCoroutine(BreakStrike());
                return true;
            }
            // Do not spend an out-of-range attempt on a normal swing or queue a combo.
            return input.AttackPressed || Time.time<breakRequest;
        }

        IEnumerator BreakStrike()
        {
            PerformingBreakStrike=attacking=true;
            comboQueued=false;
            breakRequest=bufferedAttack=-1;
            combatant.IsBlocking=combatant.IsDeflectActive=combatant.IsParryActive=false;
            combatant.ActionLocked=true;
            combatant.SetInvulnerable(true);
            movement.SetExternalControl(true);
            enemy.BeginDeathblowExecution();
            var victim=enemy.GetComponent<CharacterAnimatorBridge>();
            bool lethal=opponent.CanFinish;
            int damage=opponent.BreakDamage;
            var view=Camera.main;
            if(view) strikeCamera=view.GetComponent<ThirdPersonCamera>();
            if(strikeCamera) strikeCamera.BeginBreakShot(enemy.transform);
            FaceEnemy();
            FaceVictimTowardPlayer(enemy.transform);
            animatorBridge.PlayActionState("DuelRush",0,.23f);
            float deadline=Time.time+.32f;
            while(Time.time<deadline)
            {
                var distance=Vector3.ProjectOnPlane(enemy.transform.position-transform.position,Vector3.up);
                if(distance.magnitude<=1.42f) break;
                movement.MoveExternal(distance.normalized*Mathf.Min(distance.magnitude-1.38f,17*Time.deltaTime));
                yield return null;
            }
            // The approach respects the wall and both controllers. Never land a remote blow.
            if((enemy.transform.position-transform.position).sqrMagnitude>4.84f)
            {
                ReleaseStrike();
                enemy.CompleteBreakStrike(0);
                yield break;
            }

            FaceEnemy();
            animatorBridge.PlayActionState("DuelCross",1,.48f);
            yield return new WaitForSeconds(.24f);
            var point=enemy.transform.position+Vector3.up;
            var right=transform.right;
            effects.Streak(point-right*.94f-Vector3.up*.49f,point+right*.94f+Vector3.up*.49f,false);
            CombatVfxService.Play(HitResult.Deflected,point,-transform.forward);
            victim.PlayHitReaction(.45f);
            yield return new WaitForSeconds(.20f);
            animatorBridge.PlayActionState(lethal?"DuelFinish":"DuelHeavy",2,.87f);
            yield return new WaitForSeconds(lethal ? .38f : .47f);
            effects.Streak(point+right*.88f+Vector3.up,point-right*.68f-Vector3.up*.74f,false);
            CombatVfxService.Play(lethal?HitResult.Killed:HitResult.Parried,point,-transform.forward);
            if(lethal)
            {
                // The boss death event immediately transfers both actors and the camera to DuelSequence.
                ReleaseStrike();
                enemy.CompleteDeathblow();
                yield break;
            }
            enemy.CompleteBreakStrike(damage);
            opponent.RecoverFromBreak();
            victim.PlayHitReaction(.42f);
            Announce("TRỌNG KÍCH   −"+damage+" HP");
            yield return new WaitForSeconds(.28f);
            ReleaseStrike();
        }

        void ReleaseStrike()
        {
            if(strikeCamera) strikeCamera.EndBreakShot();
            movement.SetExternalControl(false);
            combatant.SetInvulnerable(false);
            combatant.ActionLocked=attacking=PerformingBreakStrike=false;
            comboIndex=0;
            bufferedAttack=breakRequest=-1;
        }
    }
}
