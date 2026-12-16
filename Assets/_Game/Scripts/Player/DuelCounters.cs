using System.Collections;
using SekiroLike.AI;
using SekiroLike.Combat;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Player
{
    public partial class PlayerCombat
    {
        public const float IssenWindow = .09f;
        public const float ReflexWindow = .135f;
        public const int MaxReflex = 3;
        public int Reflex { get; private set; }
        public bool ReflexReady => Reflex == MaxReflex && Time.time <= followUpUntil && enemy &&
            (enemy.transform.position-transform.position).sqrMagnitude <= 81;
        public string CounterNotice => Time.time < noticeUntil ? notice : null;
        BossEnemyAI opponent;
        Combatant enemy;
        DuelEffects effects;
        int armedBeat = -1;
        float followUpUntil = -1, noticeUntil, lastDodge = -1, counterRecoveryUntil;
        bool reflexRunning;
        string notice;

        public void BindDuel(BossEnemyAI boss, DuelEffects visuals)
        {
            opponent = boss;
            enemy = boss.GetComponent<Combatant>();
            effects = visuals;
        }

        public static bool InWindow(float secondsToImpact, float window) =>
            secondsToImpact >= 0 && secondsToImpact <= window;

        bool TryDuelCounter()
        {
            if (!opponent || !opponent.enabled || enemy.IsDead || enemy.IsDeathblowVulnerable) return false;
            if (ReflexReady && Time.time <= bufferedAttack && !input.BlockHeld)
            {
                bufferedAttack = -1;
                StartCoroutine(ReflexCombo());
                return true;
            }
            // A queued normal combo never becomes an Issen. Require one fresh press for this hit.
            if (!input.AttackPressed || input.BlockHeld || !opponent.CanIssen ||
                !InWindow(Mathf.Max(0,opponent.WindupEnd-Time.time),IssenWindow)) return false;
            armedBeat = opponent.Beat;
            bufferedAttack = -1;
            combatant.IsBlocking = combatant.IsDeflectActive = combatant.IsParryActive = false;
            return true;
        }

        // Called once on the actual damage frame, after movement and all input sampling.
        public bool ResolveDuelCounter(bool inPath, bool originInPath)
        {
            if (combatant.IsDead || combatant.IsStaggered || !isActiveAndEnabled || !opponent) return false;
            if (movement.Dodging && movement.DodgeStarted != lastDodge && originInPath &&
                InWindow(Mathf.Max(0,opponent.WindupEnd - movement.DodgeStarted), ReflexWindow))
            {
                lastDodge = movement.DodgeStarted;
                Reflex = Mathf.Min(MaxReflex,Reflex+1);
                followUpUntil = Time.time + 1.05f;
                combatant.Posture.RecoverPosture(15);
                effects.Streak(movement.DodgeOrigin + Vector3.up,transform.position + Vector3.up*.5f,true);
                CombatVfxService.Play(HitResult.Deflected, movement.DodgeOrigin+Vector3.up, transform.forward);
                Announce("NÉ PHẢN XẠ");
                return true;
            }

            if (!inPath || armedBeat != opponent.Beat || !opponent.CanIssen ||
                movement.Dodging || combatant.ActionLocked) return false;
            armedBeat = -1;
            bool distant = opponent.ActiveMove.Style == DuelStyle.Shot;
            counterRecoveryUntil = Time.time + .30f;
            FaceEnemy();
            animatorBridge?.PlayActionState("DuelCross",1,.46f);
            combatant.Posture.RecoverPosture(24);
            effects.Streak(transform.position - transform.right + Vector3.up*.55f,
                enemy.transform.position + Vector3.up*1.8f + transform.right, false);
            Announce(distant ? "ISSEN   ·   PHẢN XẠ" : "ISSEN   ·   NHẤT THIỂM");
            CounterHit(distant ? 26 : 35, 42, .54f);
            return true;
        }

        void Announce(string text)
        {
            notice = text;
            noticeUntil = Time.time+.79f;
        }

        void FaceEnemy()
        {
            var direction = enemy.transform.position-transform.position;
            direction.y = 0;
            if (direction.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(direction);
        }

        void CounterHit(float hp, float posture, float stun)
        {
            CombatVfxService.Play(HitResult.Parried,enemy.transform.position+Vector3.up, -transform.forward);
            enemy.Health.TakeDamage(hp);
            if (enemy.IsDead) return;
            enemy.Posture.AddPostureDamage(posture);
            if (!enemy.IsStaggered) enemy.TriggerStagger(stun);
        }

        IEnumerator ReflexCombo()
        {
            reflexRunning = true;
            Reflex = 0;
            bufferedAttack = -1;
            combatant.IsBlocking = combatant.IsDeflectActive = combatant.IsParryActive = false;
            combatant.ActionLocked = true;
            combatant.SetInvulnerable(true);
            Announce("PHẢN KÍCH   ·   TAM LIÊN");
            FaceEnemy();
            var motor = GetComponent<CharacterController>();
            var start = transform.position;
            animatorBridge?.PlayActionState("DuelRush",0,.2f);
            float deadline = Time.time+.23f;
            while (Time.time < deadline && !enemy.IsDead)
            {
                var delta = enemy.transform.position - transform.position;
                delta.y = 0;
                if (delta.magnitude <= 1.9f) break;
                motor.Move(delta.normalized*Mathf.Min(delta.magnitude-1.85f,34f*Time.deltaTime));
                yield return null;
            }
            effects.Streak(start+Vector3.up,transform.position+Vector3.up,true);
            for (int i=0;i<3 && !enemy.IsDead && !enemy.IsDeathblowVulnerable;i++)
            {
                FaceEnemy();
                animatorBridge?.PlayActionState(i == 0 ? "DuelQuick" : i == 1 ? "DuelCross" : "DuelFinish",i,.26f);
                yield return new WaitForSeconds(.105f);
                if (enemy.IsDead || (enemy.transform.position-transform.position).sqrMagnitude > 12.25f) break;
                var across = transform.right * (i==1 ? -1 : 1);
                effects.Streak(enemy.transform.position-across+Vector3.up*.5f,
                    enemy.transform.position+across+Vector3.up*1.7f,false);
                CounterHit(i == 2 ? 28 : 17,i == 2 ? 28 : 14,.52f);
                yield return new WaitForSeconds(.14f);
            }
            combatant.SetInvulnerable(false);
            combatant.ActionLocked = false;
            reflexRunning = false;
            bufferedAttack = -1;
        }
    }
}
