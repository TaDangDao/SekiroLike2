using SekiroLike.Combat;
using SekiroLike.Core;
using SekiroLike.Player;
using UnityEngine;

namespace SekiroLike.AI
{
    public partial class BossEnemyAI
    {
        DuelMove[] duelMoves;
        float[] readyAt;
        PlayerCombat duelist;
        PlayerMovement movement;
        DuelEffects effects;
        int last = -1, previous = -1, hit, side = 1, stormToken = -1;
        float startTime, endRecovery, nextStep, travelDone, guardUntil;
        bool mobile, committed, released;
        Vector3 facing, mark;

        public DuelMove ActiveMove { get; private set; }
        public DuelBossRoster.Commander Profile { get; private set; }
        public int BreakDamage => Profile.BreakDamage(health.maxHealth);
        public bool CanFinish => health.CurrentHealth <= BreakDamage;
        public int Beat { get; private set; }
        public int StrikeNumber => hit + 1;
        public bool CanIssen => ActiveMove != null && ActiveMove.Issen && !combatant.IsStaggered;
        public float TellProgress => Mathf.InverseLerp(startTime, WindupEnd,Time.time);
        public bool Guarding => combatant && combatant.IsBlocking;

        public void ConfigureDuel(string region, Combatant player)
        {
            if (duelMoves != null) return;
            Profile=Resources.Load<DuelBossRoster>("DuelBossRoster").Find(region);
            Profile.Dress(animatorBridge.animator);
            target = player.transform;
            CacheTargetComponents();
            duelist = player.GetComponent<PlayerCombat>();
            movement = player.GetComponent<PlayerMovement>();
            effects = gameObject.AddComponent<DuelEffects>();
            duelist.BindDuel(this,effects);
            duelMoves = DuelMove.Create(region,patterns);
            readyAt = new float[duelMoves.Length];
            mobile = region == "southern_coast" || region == "eastern_shoals";
            health.maxHealth = Mathf.Round(health.maxHealth*1.35f);
            health.ResetHealth();
            combatant.Posture.maxPosture = Mathf.Round(combatant.Posture.maxPosture * 1.27f);
            combatant.Posture.recoveryRate = 8;
            combatant.Posture.recoveryDelay = 3.1f;
            combatant.deathOnPostureBreak = true;
            combatant.deathblowVulnerableDuration = Profile.breakSeconds;
            combatant.defendedPushbackChance = 0;
            if (region == "storm_highlands") player.GetComponent<PlayerPierceCounter>().counterRange = 5.4f;
        }

        // Resolve strikes after Update, so either input binding can respond on the impact frame.
        void LateUpdate()
        {
            if (duelMoves == null || combatant.IsDead || !targetCombatant || targetCombatant.IsDead) return;
            if (combatant.IsStaggered)
            {
                if (State != BossState.Stagger)
                {
                    CancelBeat();
                    State = BossState.Stagger;
                    animatorBridge?.PlayStagger(.35f);
                }
                return;
            }

            if (ActiveMove != null)
            {
                TickBeat();
                return;
            }
            if (Time.time < endRecovery) return;
            int phase = CalculatePhase();
            if (phase > CurrentPhase)
            {
                CurrentPhase = phase;
                State = BossState.PhaseShift;
                animatorBridge?.PlayActionState("DuelBack",0,.34f);
                nextAttackTime = endRecovery = Time.time+.58f;
                controller.Move(-transform.forward*.65f);
                return;
            }

            FaceTarget();
            float range = FlatDistance(target.position, transform.position);
            combatant.IsBlocking = Time.time < guardUntil;
            if (combatant.IsBlocking) return;
            if (Time.time >= nextAttackTime)
            {
                int index = SelectMove(range);
                if (index >= 0)
                {
                    StartMove(index);
                    return;
                }
            }
            State = BossState.Chase;
            Vector3 delta = Vector3.ProjectOnPlane(target.position-transform.position,Vector3.up).normalized;
            float speed = GetMoveSpeed() * (range > 6 ? 1.52f : 1.13f);
            Vector3 step = range > (mobile ? 9 : 2.3f) ? delta :
                mobile && range < 5 ? -delta : transform.right * side * .68f;
            controller.SimpleMove(step*speed);
            animatorBridge?.ReportLocomotionSpeed(step.magnitude*speed);
            if (Time.time > nextStep)
            {
                nextStep = Time.time+1.8f;
                side *= -1;
                if (range < 3.6f)
                {
                    guardUntil = Time.time + .34f;
                    combatant.IsBlocking = true;
                    nextAttackTime = Mathf.Max(nextAttackTime,guardUntil);
                }
            }
        }

        static float FlatDistance(Vector3 a,Vector3 b)
        {
            var delta = a-b;
            return Mathf.Sqrt(delta.x*delta.x + delta.z*delta.z);
        }

        int SelectMove(float range)
        {
            int best = -1;
            float high = float.NegativeInfinity;
            for (int i=0; i<duelMoves.Length; i++)
            {
                var move = duelMoves[i];
                var p = move.Pattern;
                if (CurrentPhase < p.minPhase || range > p.range || Time.time < readyAt[i]) continue;
                float score = Random.value + .19f*p.minPhase;
                if (i == last) score -= 2;
                if (i == previous) score -= .45f;
                if (range < 3.3f && (move.Travel > 0 || move.Ranged)) score -= .75f;
                if (targetCombatant.IsBlocking && !move.Guardable) score += .46f;
                if (move.Travel > 0 && range > 4) score += .35f;
                if (score > high) { best = i; high = score; }
            }
            return best;
        }

        void StartMove(int index)
        {
            previous = last;
            last = index;
            ActiveMove = duelMoves[index];
            CurrentPattern = ActiveMove.Pattern;
            readyAt[index] = Time.time + CurrentPattern.cooldown;
            hit = 0;
            side *= -1;
            BeginBeat();
        }

        void BeginBeat()
        {
            Beat++;
            State = ActiveMove.Ranged ? BossState.SpecialAttack : BossState.AttackPattern;
            var p = CurrentPattern;
            float interval = ActiveMove.Preparation(hit,CurrentPhase);
            startTime = Time.time;
            WindupEnd = startTime + interval;
            travelDone = 0;
            released = committed = false;
            AimAtTarget();
            animatorBridge?.ReportLocomotionSpeed(0);
            // Reserve W + Space for the counter. DebugCombatUI draws the only label.
            if (p.isPierce) pierceWarningUI.Show(interval,false);
            if (ActiveMove.Style == DuelStyle.Storm)
            {
                stormToken = targetSpecialDefense.BeginLightningThreat(combatant,WindupEnd-startTime,false);
            }
            if (hit == 0 && ActiveMove.Style == DuelStyle.Flank)
                animatorBridge?.PlayActionState(side>0 ? "DuelRight" : "DuelLeft",0,interval);
            else if (hit == 0 && ActiveMove.Style == DuelStyle.Rush)
                animatorBridge?.PlayActionState("DuelRush",0,interval);
            else if (ActiveMove.Style == DuelStyle.Leap || ActiveMove.Ranged) PlayStrike();
            else animatorBridge?.PlayActionState("Block",0,interval);
        }

        void PlayStrike()
        {
            released = true;
            var p = CurrentPattern;
            string state = hit > 0 ? (hit == p.comboHits-1 ? "DuelFinish" : hit%2 == 1 ? "DuelCross" : "DuelQuick")
                : ActiveMove.Style switch {
                    DuelStyle.Leap => "DuelLeap",
                    DuelStyle.Heavy or DuelStyle.Blast or DuelStyle.Storm => "DuelHeavy",
                    DuelStyle.Sweep => "SkillWhirlwind",
                    DuelStyle.Flank or DuelStyle.Feint => "DuelCross",
                    DuelStyle.Rush => "DuelQuick",
                    _ => null
                };
            float hold = WindupEnd-Time.time+.13f;
            if (state != null) animatorBridge?.PlayActionState(state,hit,hold);
            else animatorBridge?.PlayAttack(Mathf.Max(0,p.animationIndex),hold);
        }

        void AimAtTarget()
        {
            mark = target.position;
            mark.y = transform.position.y;
            facing = (mark-transform.position).normalized;
            if (facing.sqrMagnitude < .01f) facing = transform.forward;
        }

        void TickBeat()
        {
            float t = TellProgress;
            float remaining = WindupEnd-Time.time;
            if (!committed)
            {
                AimAtTarget();
                transform.rotation = Quaternion.LookRotation(facing);
                committed = remaining <= (ActiveMove.Ranged ? .32f : .23f);
            }
            if (!released && remaining <= (ActiveMove.Style==DuelStyle.Heavy ? .43f : .32f)) PlayStrike();
            if (hit == 0 && (ActiveMove.Travel > 0 || ActiveMove.Style == DuelStyle.Flank))
            {
                float fraction = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.04f,.83f,t));
                float step = fraction-travelDone;
                travelDone = fraction;
                Vector3 motion = ActiveMove.Style == DuelStyle.Flank ? transform.right*(side*step*1.95f) :
                    facing*Mathf.Min(step*ActiveMove.Travel, Mathf.Max(0, FlatDistance(transform.position,mark)-1.65f));
                controller.Move(motion);
            }

            var style = ActiveMove.Style;
            float travelLeft = hit==0 ? Mathf.Min((1-travelDone)*ActiveMove.Travel,
                Mathf.Max(0,FlatDistance(transform.position,mark)-1.65f)) : 0;
            effects.Forecast(ActiveMove,transform.position + facing*travelLeft,facing,mark,t,committed);
            if (style == DuelStyle.Shot || style == DuelStyle.Storm)
                effects.Aim(transform.position+Vector3.up*1.6f,mark+Vector3.up,style == DuelStyle.Storm ? DuelEffects.Cyan : DuelEffects.Gold,t);
            if (remaining > 0) return;
            ResolveBeat();
            effects.ClearWarning();
            if (!enabled || combatant.IsDead || targetCombatant.IsDead) return;
            if (combatant.IsStaggered) { CancelBeat(); return; }
            if (++hit < CurrentPattern.comboHits)
            {
                BeginBeat();
                return;
            }
            float recovery = CurrentPattern.recoveryTime * (CurrentPhase == 3 ? .69f : .84f);
            CancelBeat();
            State = BossState.Recover;
            endRecovery = Time.time+recovery;
            nextAttackTime = endRecovery + .14f;
            nextStep = endRecovery;
        }

        void ResolveBeat()
        {
            if (stormToken >= 0 && targetSpecialDefense.IsLightningResolved(stormToken)) return;
            bool inPath = ActiveMove.Covers(transform.position,facing,mark,target.position);
            bool inOldPath = movement.Dodging && ActiveMove.Covers(transform.position,facing,mark,movement.DodgeOrigin);
            if (ActiveMove.Style != DuelStyle.Storm && duelist.ResolveDuelCounter(inPath,inOldPath)) return;
            if (!ActiveMove.Ranged && ActiveMove.Style != DuelStyle.Thrust && ActiveMove.Style != DuelStyle.Sweep)
                effects.Swing(transform.position, facing, ActiveMove.Reach, hit % 2 == 0, ActiveMove.Guardable);
            if (!inPath || (ActiveMove.Style == DuelStyle.Sweep && target.position.y-transform.position.y > .36f)) return;
            var p = CurrentPattern;
            var point = target.position+Vector3.up;
            var damage = new DamageData(p.healthDamage,p.postureDamage,p.staggerDuration,ActiveMove.Guardable,
                combatant,facing,point,!ActiveMove.Guardable,p.isPierce);
            var outcome = targetCombatant.ReceiveHit(damage);
            if (outcome != HitResult.None) CombatVfxService.Play(outcome,point,-facing);
        }

        void CancelBeat()
        {
            if (stormToken >= 0) targetSpecialDefense.ClearLightningThreat(stormToken);
            stormToken = -1;
            ActiveMove = null;
            CurrentPattern = null;
            WindupEnd = 0;
            combatant.IsBlocking = false;
            guardUntil = 0;
            effects.ClearWarning();
            pierceWarningUI.Hide();
        }

        public void RecoverFromBreak()
        {
            CancelBeat();
            State=BossState.Recover;
            nextAttackTime=endRecovery=Time.time+.46f;
        }

        void OnDisable()
        {
            if (duelMoves != null && effects && combatant && pierceWarningUI) CancelBeat();
        }
    }
}
