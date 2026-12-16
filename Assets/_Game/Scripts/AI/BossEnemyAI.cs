using System.Collections;
using SekiroLike.Combat;
using SekiroLike.Core;
using SekiroLike.Player;
using SekiroLike.UI;
using UnityEngine;

namespace SekiroLike.AI
{
    // BossEnemyAI uses serializable attack patterns so the prototype can expand into phase-based boss behavior.
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Combatant))]
    public partial class BossEnemyAI : MonoBehaviour
    {
        public enum BossState
        {
            Idle,
            Engage,
            Chase,
            ChooseAttack,
            AttackPattern,
            SpecialAttack,
            PhaseShift,
            Recover,
            Stagger,
            Dead
        }

        [System.Serializable]
        public class AttackPattern
        {
            public string name = "Slash";
            public float range = 2.6f;
            public float windupTime = 0.35f;
            public float activeTime = 0.2f;
            public float recoveryTime = 0.55f;
            public float healthDamage = 18f;
            public float postureDamage = 28f;
            public float staggerDuration = 0.9f;
            public float cooldown = 1.2f;
            public bool canBeParried = true;
            public int minPhase = 1;
            public int comboHits = 1;
            public float comboInterval = 0.12f;
            public int animationIndex = -1;
            public bool isLightningReversal;
            public bool isRangedStrike;
            public bool isPierce;
            public float lightningCounterWindow = 1.25f;
            public string warningText;
        }

        public Transform target;
        public Hitbox meleeHitbox;
        public string bossTitle = "Kurotsume, Heir of the Drowned Bell";
        public float detectionRange = 22f;
        public float moveSpeed = 2.8f;
        public float phaseTwoMoveSpeed = 3.35f;
        public float phaseThreeMoveSpeed = 3.8f;
        public float turnSpeed = 9f;
        [Range(0.05f, 0.95f)] public float phaseTwoHealthThreshold = 0.66f;
        [Range(0.05f, 0.95f)] public float phaseThreeHealthThreshold = 0.33f;
        public float phaseShiftPause = 1.1f;
        public Color lightningColor = new Color(0.45f, 0.85f, 1f, 1f);
        public AttackPattern[] patterns = new AttackPattern[9];
        public BossState State { get; private set; }
        public float WindupEnd { get; private set; }
        public AttackPattern CurrentPattern { get; private set; }
        public int CurrentPhase { get; private set; } = 1;

        CharacterController controller;
        Combatant combatant;
        HealthComponent health;
        CharacterAnimatorBridge animatorBridge;
        Combatant targetCombatant;
        PlayerSpecialDefense targetSpecialDefense;
        PierceAttackWarningUI pierceWarningUI;
        float nextAttackTime;
        bool attackRunning;
        bool phaseShiftRunning;
        int patternCursor;
        int announcedPhase = 1;

        void Awake()
        {
            // Awake sets boss-specific combat rules, caches components, and ensures attack data exists.
            // Awake caches components and ensures the boss always has a usable pattern table.
            controller = GetComponent<CharacterController>();
            combatant = GetComponent<Combatant>();
            health = GetComponent<HealthComponent>();
            animatorBridge = GetComponent<CharacterAnimatorBridge>();
            pierceWarningUI = GetComponent<PierceAttackWarningUI>();
            if (pierceWarningUI == null)
            {
                pierceWarningUI = gameObject.AddComponent<PierceAttackWarningUI>();
            }

            combatant.deathOnPostureBreak = true;
            combatant.defendedPushbackChance = 0.1f;
            combatant.defendedPushbackDistance = 0.75f;

            if (meleeHitbox != null)
            {
                meleeHitbox.owner = combatant;
            }

            EnsureDefaultPatterns();
        }

        void Start()
        {
            // Start acquires the player and shows the intro popup after the scene has finished initialization.
            // Start finds the player once the scene has finished creating all combatants.
            AcquireTarget();
        }

        void Update()
        {
            // Update evaluates phase, target validity, distance, and attack cooldown before moving or attacking.
            // Update runs the boss state machine: target, phase, approach, choose, attack, or recover.
            if (combatant.IsDead)
            {
                State = BossState.Dead;
                return;
            }

            if (duelMoves != null) return;
            UpdatePhase();

            if (combatant.IsStaggered)
            {
                State = BossState.Stagger;
                return;
            }

            if (target == null)
            {
                AcquireTarget();
                State = BossState.Idle;
                return;
            }

            float distance = Vector3.Distance(transform.position, target.position);
            if (distance > detectionRange)
            {
                State = BossState.Idle;
                return;
            }

            FaceTarget();

            if (attackRunning || phaseShiftRunning)
            {
                return;
            }

            AttackPattern pattern = ChoosePattern(distance);
            if (pattern != null && Time.time >= nextAttackTime)
            {
                StartCoroutine(AttackRoutine(pattern));
                return;
            }

            State = BossState.Chase;
            Vector3 direction = target.position - transform.position;
            direction.y = 0f;
            // SimpleMove applies CharacterController gravity internally while moving horizontally toward the player.
            float moveSpeedThisPhase = GetMoveSpeed();
            controller.SimpleMove(direction.normalized * moveSpeedThisPhase);
            animatorBridge?.ReportLocomotionSpeed(moveSpeedThisPhase);
        }

        void EnsureDefaultPatterns()
        {
            // A short authored moveset belongs to its commander. Only use the fallback for an empty set.
            if (patterns == null || !System.Array.Exists(patterns, pattern => pattern != null))
            {
                patterns = new[]
                {
                    new AttackPattern { name = "Single Slash", range = 2.9f, windupTime = 0.32f, activeTime = 0.18f, recoveryTime = 0.42f, healthDamage = 18f, postureDamage = 28f, cooldown = 1.1f, minPhase = 1, animationIndex = 0 },
                    new AttackPattern { name = "Ashina Cross", range = 3.1f, windupTime = 0.24f, activeTime = 0.13f, recoveryTime = 0.42f, healthDamage = 13f, postureDamage = 20f, cooldown = 1.35f, minPhase = 1, comboHits = 2, comboInterval = 0.11f, animationIndex = 0 },
                    new AttackPattern { name = "Bell Spiral", range = 3.25f, windupTime = 0.26f, activeTime = 0.12f, recoveryTime = 0.48f, healthDamage = 10f, postureDamage = 17f, cooldown = 1.55f, minPhase = 1, comboHits = 3, comboInterval = 0.12f, animationIndex = 1 },
                    new AttackPattern { name = "Sweeping Storm", range = 3.45f, windupTime = 0.22f, activeTime = 0.12f, recoveryTime = 0.44f, healthDamage = 11f, postureDamage = 18f, cooldown = 1.45f, minPhase = 2, comboHits = 4, comboInterval = 0.1f, animationIndex = 0 },
                    new AttackPattern { name = "Fivefold Bell Chain", range = 3.65f, windupTime = 0.28f, activeTime = 0.11f, recoveryTime = 0.58f, healthDamage = 9f, postureDamage = 16f, cooldown = 1.8f, minPhase = 2, comboHits = 5, comboInterval = 0.095f, animationIndex = 0 },
                    new AttackPattern { name = "Bell Splitter", range = 3.9f, windupTime = 0.66f, activeTime = 0.24f, recoveryTime = 0.78f, healthDamage = 30f, postureDamage = 55f, cooldown = 2.1f, minPhase = 2, animationIndex = 4 },
                    new AttackPattern { name = "Drowned Lightning", range = 18f, windupTime = 0.85f, recoveryTime = 0.9f, healthDamage = 40f, postureDamage = 75f, cooldown = 4.4f, canBeParried = false, minPhase = 2, animationIndex = 4, isLightningReversal = true, lightningCounterWindow = 1.35f, warningText = "LIGHTNING: jump, then attack before landing to reverse it." },
                    new AttackPattern { name = "Storm Burial", range = 18f, windupTime = 0.62f, activeTime = 0.1f, recoveryTime = 0.65f, healthDamage = 46f, postureDamage = 85f, staggerDuration = 1.35f, cooldown = 3.25f, canBeParried = false, minPhase = 3, animationIndex = 4, isLightningReversal = true, lightningCounterWindow = 1.15f, warningText = "PHASE 3 LIGHTNING: jump now, attack in the air." },
                    new AttackPattern { name = "Kurotsume Verdict", range = 3.85f, windupTime = 0.18f, activeTime = 0.1f, recoveryTime = 0.5f, healthDamage = 10f, postureDamage = 22f, cooldown = 1.35f, minPhase = 3, comboHits = 5, comboInterval = 0.08f, animationIndex = 0 }
                };
            }
        }

        void UpdatePhase()
        {
            // UpdatePhase compares the calculated health phase with the current phase and triggers one popup per phase.
            // Health thresholds unlock stronger moves and briefly pause the boss for a readable phase shift.
            int newPhase = CalculatePhase();
            if (newPhase <= CurrentPhase)
            {
                return;
            }

            CurrentPhase = newPhase;
            if (CurrentPhase > announcedPhase)
            {
                announcedPhase = CurrentPhase;
                StartCoroutine(PhaseShiftRoutine(CurrentPhase));
            }
        }

        int CalculatePhase()
        {
            // CalculatePhase returns 1, 2, or 3 by comparing normalized health against inspector thresholds.
            // Lower normalized health maps to later boss phases.
            if (health == null)
            {
                return 1;
            }

            if (health.Normalized <= phaseThreeHealthThreshold)
            {
                return 3;
            }

            return health.Normalized <= phaseTwoHealthThreshold ? 2 : 1;
        }

        float GetMoveSpeed()
        {
            // GetMoveSpeed returns faster chase speeds in later phases to make low-health boss pressure stronger.
            // Later phases close distance faster so the player cannot kite the boss forever.
            if (CurrentPhase >= 3)
            {
                return phaseThreeMoveSpeed;
            }

            return CurrentPhase >= 2 ? phaseTwoMoveSpeed : moveSpeed;
        }

        AttackPattern ChoosePattern(float distance)
        {
            if (Time.time < nextAttackTime) return null;
            // ChoosePattern rotates through eligible attacks so the boss feels varied without random spikes.
            State = BossState.ChooseAttack;
            for (int i = 0; i < patterns.Length; i++)
            {
                patternCursor = (patternCursor + 1) % patterns.Length;
                AttackPattern pattern = patterns[patternCursor];
                if (pattern != null && pattern.minPhase <= CurrentPhase && distance <= pattern.range)
                {
                    return pattern;
                }
            }

            return null;
        }

        void AcquireTarget()
        {
            // AcquireTarget finds a living player Combatant and caches extra components needed by special attacks.
            // The boss searches for the player combatant instead of relying on hard-coded scene names.
            Combatant[] combatants = FindObjectsByType<Combatant>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (Combatant candidate in combatants)
            {
                if (candidate.team == Team.Player && !candidate.IsDead)
                {
                    target = candidate.transform;
                    CacheTargetComponents();
                    return;
                }
            }
        }

        void CacheTargetComponents()
        {
            // CacheTargetComponents reads components from target once so lightning timing code avoids repeated lookups.
            // Cached player components let special attacks avoid GetComponent calls during tight timing windows.
            targetCombatant = target != null ? target.GetComponent<Combatant>() : null;
            targetSpecialDefense = target != null ? target.GetComponent<PlayerSpecialDefense>() : null;
        }

        void FaceTarget()
        {
            // FaceTarget rotates toward the player using turnSpeed as interpolation strength.
            // FaceTarget keeps melee hitboxes aligned with the current player position.
            Vector3 direction = target.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f)
            {
                return;
            }

            Quaternion rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotation, turnSpeed * Time.deltaTime);
        }

        IEnumerator AttackRoutine(AttackPattern pattern)
        {
            // pattern contains timing, damage, combo count, range, and animation index for this attack sequence.
            // AttackRoutine dispatches either a normal melee combo or a special counterable attack.
            CurrentPattern = pattern;
            WindupEnd = Time.time + pattern.windupTime;
            if (pattern.isLightningReversal)
            {
                yield return LightningRoutine(pattern);
                yield break;
            }

            if (pattern.isRangedStrike)
            {
                yield return RangedStrikeRoutine(pattern);
                yield break;
            }

            attackRunning = true;
            State = BossState.AttackPattern;
            nextAttackTime = Time.time + pattern.cooldown * (CurrentPhase >= 2 ? 0.75f : 1f);
            int animationIndex = pattern.animationIndex >= 0 ? pattern.animationIndex : patternCursor;
            float totalDuration = pattern.windupTime + pattern.recoveryTime + pattern.comboHits * pattern.activeTime + Mathf.Max(0, pattern.comboHits - 1) * pattern.comboInterval;
            // totalDuration keeps the animation bridge locked for the full windup-active-recovery combo length.
            animatorBridge?.PlayAttack(animationIndex, totalDuration);
            if (pattern.isPierce)
            {
                pierceWarningUI?.Show(pattern.windupTime + pattern.activeTime + Mathf.Max(0, pattern.comboHits - 1) * pattern.comboInterval);
            }

            yield return new WaitForSeconds(pattern.windupTime);

            for (int hit = 0; hit < Mathf.Max(1, pattern.comboHits); hit++)
            {
                // Mathf.Max guarantees every pattern produces at least one hit even if comboHits is tuned to zero.
                if (meleeHitbox != null)
                {
                    meleeHitbox.SetDamage(pattern.healthDamage, pattern.postureDamage, pattern.staggerDuration, pattern.canBeParried, pattern.isPierce);
                    meleeHitbox.EnableFor(pattern.activeTime);
                }

                yield return new WaitForSeconds(pattern.activeTime);

                if (hit < pattern.comboHits - 1)
                {
                    animatorBridge?.PlayAttack(animationIndex + hit + 1, pattern.comboInterval + pattern.activeTime);
                    yield return new WaitForSeconds(pattern.comboInterval);
                }
            }

            yield return new WaitForSeconds(pattern.recoveryTime);
            State = BossState.Recover;
            attackRunning = false;
        }

        IEnumerator RangedStrikeRoutine(AttackPattern pattern)
        {
            // pattern is a direct ranged strike; its range controls whether the player can be hit after the windup.
            // RangedStrikeRoutine supports bow and magic bosses without requiring projectile prefab assets.
            attackRunning = true;
            State = BossState.SpecialAttack;
            CacheTargetComponents();
            nextAttackTime = Time.time + pattern.cooldown * (CurrentPhase >= 2 ? 0.8f : 1f);
            int animationIndex = pattern.animationIndex >= 0 ? pattern.animationIndex : 2;
            animatorBridge?.PlayAttack(animationIndex, pattern.windupTime + pattern.activeTime + pattern.recoveryTime);

            if (!string.IsNullOrEmpty(pattern.warningText))
            {
                TutorialPopupSystem.Instance?.ShowWarning(pattern.warningText, pattern.windupTime + pattern.activeTime);
            }

            Transform cachedTarget = target;
            if (cachedTarget != null)
            {
                StartCoroutine(RangedTelegraphRoutine(cachedTarget, pattern.windupTime + pattern.activeTime, pattern.canBeParried ? Color.yellow : lightningColor));
            }

            yield return new WaitForSeconds(pattern.windupTime);

            if (targetCombatant != null && !targetCombatant.IsDead && target != null && Vector3.Distance(transform.position, target.position) <= pattern.range)
            {
                Vector3 direction = target.position - transform.position;
                // bypassGuard is the inverse of canBeParried so some magic attacks must be dodged while arrows can be defended.
                DamageData rangedDamage = new DamageData(pattern.healthDamage, pattern.postureDamage, pattern.staggerDuration, pattern.canBeParried, combatant, direction, target.position + Vector3.up, !pattern.canBeParried, pattern.isPierce);
                targetCombatant.ReceiveHit(rangedDamage);
            }

            yield return new WaitForSeconds(pattern.recoveryTime);
            State = BossState.Recover;
            attackRunning = false;
        }

        IEnumerator LightningRoutine(AttackPattern pattern)
        {
            // pattern is the lightning attack definition; its counter window controls the player's reversal timing.
            // LightningRoutine creates a Genichiro-style attack that must be reversed in the air.
            attackRunning = true;
            State = BossState.SpecialAttack;
            CacheTargetComponents();
            nextAttackTime = Time.time + pattern.cooldown * (CurrentPhase >= 3 ? 0.7f : 1f);
            int animationIndex = pattern.animationIndex >= 0 ? pattern.animationIndex : 2;
            animatorBridge?.PlayAttack(animationIndex, pattern.windupTime + pattern.lightningCounterWindow + pattern.recoveryTime);
            TutorialPopupSystem.Instance?.ShowWarning(string.IsNullOrEmpty(pattern.warningText) ? "LIGHTNING: jump, then attack before landing to reverse it." : pattern.warningText, pattern.windupTime + pattern.lightningCounterWindow);

            yield return new WaitForSeconds(pattern.windupTime);

            int token = -1;
            if (targetSpecialDefense != null)
            {
                // The token links this boss routine to the player's matching lightning warning.
                token = targetSpecialDefense.BeginLightningThreat(combatant, pattern.lightningCounterWindow);
            }

            if (target != null)
            {
                StartCoroutine(LightningBeamRoutine(target, pattern.lightningCounterWindow));
            }

            yield return new WaitForSeconds(pattern.lightningCounterWindow);

            if (targetCombatant != null && !targetCombatant.IsDead && (targetSpecialDefense == null || !targetSpecialDefense.IsLightningResolved(token)))
            {
                // bypassGuard is true because lightning cannot be blocked or parried on the ground.
                DamageData lightningDamage = new DamageData(pattern.healthDamage, pattern.postureDamage, pattern.staggerDuration, false, combatant, Vector3.down, targetCombatant.transform.position + Vector3.up, true);
                targetCombatant.ReceiveHit(lightningDamage);
                targetCombatant.TriggerStagger(pattern.staggerDuration);
                TutorialPopupSystem.Instance?.Show("Lightning Punishment", "Block and parry cannot stop sky lightning. Jump first, then attack to send it back.", 4f, "lightning_failed", false, true);
            }

            targetSpecialDefense?.ClearLightningThreat(token);
            yield return new WaitForSeconds(pattern.recoveryTime);
            State = BossState.Recover;
            attackRunning = false;
        }

        IEnumerator LightningBeamRoutine(Transform beamTarget, float duration)
        {
            // beamTarget is usually the player; duration is how long the warning beam is animated.
            // A simple LineRenderer beam makes the lightning tell visible without adding external assets.
            GameObject beam = new GameObject("Boss_LightningBeam");
            LineRenderer line = beam.AddComponent<LineRenderer>();
            line.positionCount = 3;
            line.startWidth = 0.08f;
            line.endWidth = 0.16f;
            line.material = CreateLightningMaterial();
            line.startColor = lightningColor;
            line.endColor = Color.white;

            float endTime = Time.time + duration;
            while (Time.time < endTime && beamTarget != null)
            {
                Vector3 start = transform.position + Vector3.up * 2.6f;
                Vector3 end = beamTarget.position + Vector3.up * 1.15f;
                Vector3 middle = (start + end) * 0.5f + Vector3.up * 1.6f + transform.right * Mathf.Sin(Time.time * 38f) * 0.4f;
                // The sine offset makes the middle control point jitter sideways like unstable lightning.
                line.SetPosition(0, start);
                line.SetPosition(1, middle);
                line.SetPosition(2, end);
                yield return null;
            }

            Destroy(beam);
        }

        IEnumerator RangedTelegraphRoutine(Transform beamTarget, float duration, Color color)
        {
            // beamTarget is tracked during windup, duration controls line lifetime, and color marks the attack type.
            // A thin line warns where a ranged strike is aimed before the damage resolves.
            GameObject beam = new GameObject("Boss_RangedTelegraph");
            LineRenderer line = beam.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.startWidth = 0.035f;
            line.endWidth = 0.035f;
            line.material = CreateLightningMaterial();
            line.startColor = color;
            line.endColor = Color.white;

            float endTime = Time.time + duration;
            while (Time.time < endTime && beamTarget != null)
            {
                line.SetPosition(0, transform.position + Vector3.up * 1.8f);
                line.SetPosition(1, beamTarget.position + Vector3.up * 1.1f);
                yield return null;
            }

            Destroy(beam);
        }

        Material CreateLightningMaterial()
        {
            // CreateLightningMaterial tries lightweight shaders in order and returns a colored material for the beam.
            // The material is generated at runtime so the prototype stays self-contained.
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material material = new Material(shader);
            material.color = lightningColor;
            return material;
        }

        IEnumerator PhaseShiftRoutine(int phase)
        {
            // phase is the newly reached phase number; it selects popup text and pauses boss action briefly.
            // Phase shifts are short readable pauses; posture is preserved so only combat pressure changes the bar.
            phaseShiftRunning = true;
            State = BossState.PhaseShift;
            animatorBridge?.PlayStagger(phaseShiftPause * 0.8f);

            string body = phase == 2
                ? "Kurotsume rings the drowned bell. His sword chains longer combos, and lightning joins the duel."
                : "The bell cracks. Phase 3 shortens recovery and calls lightning more often. Save your jump for the sky.";
            TutorialPopupSystem.Instance?.Show("Phase " + phase + ": " + bossTitle, body, 4.5f, "boss_phase_" + phase, true, true);

            yield return new WaitForSeconds(phaseShiftPause);
            phaseShiftRunning = false;
        }

        void OnDrawGizmosSelected()
        {
            // OnDrawGizmosSelected previews the encounter detection radius while editing the scene.
            // Gizmos show detection range for quick combat tuning.
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
        }
    }
}
