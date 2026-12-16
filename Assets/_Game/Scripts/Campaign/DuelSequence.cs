using System;
using System.Collections.Generic;
using SekiroLike.AI;
using SekiroLike.Core;
using SekiroLike.Player;
using SekiroLike.UI;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

namespace SekiroLike.Campaign
{
    // Reuse the gameplay camera and the actors' humanoid rigs. No second scene or video decoder.
    [DefaultExecutionOrder(500)]
    public sealed class DuelSequence : MonoBehaviour
    {
        public enum Phase { Intro, Fighting, Result, Leaving }
        public Phase Current { get; private set; }
        public float Progress { get; private set; }
        readonly List<Behaviour> suspended = new();
        readonly DuelTitles titles = new();
        DuelPresentation settings;
        DuelCamera shots;
        Combatant hero, boss;
        GameObject hud;
        bool hudVisible, performed;
        string commander;
        float duration, elapsed;
        AudioSource music;
        PlayableGraph performance;
        Action returnToCampaign;

        public void Begin(CombatSceneController scene, CampaignCombatSceneBridge match,
            DuelPresentation presentation, string region)
        {
            settings = presentation;
            hero = match.hero;
            boss = match.boss;
            hud = scene.combatHudRoot;
            shots = new DuelCamera(scene.gameplayCamera, hero.transform, boss.transform);
            commander = CampaignFront.CommanderName(region);
            titles.Introduce(commander, Array.Find(settings.introductions, item => item != null && item.region == region));
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.spatialBlend = 0;
            SuspendCombat();
            shots.Begin();
            StartShot(Phase.Intro, settings.introSeconds, settings.entrance);
        }

        void StartShot(Phase phase, float seconds, AudioClip score)
        {
            Current = phase;
            Progress = elapsed = 0;
            performed = false;
            duration = Mathf.Max(.5f,seconds);
            music.Stop();
            music.clip = score;
            music.volume = settings.volume;
            if (score) music.Play();
            enabled = true;
        }

        void Suspend(Behaviour component)
        {
            if (!component || !component.enabled) return;
            component.enabled = false;
            suspended.Add(component);
        }

        void SuspendCombat()
        {
            hudVisible = hud.activeSelf;
            hud.SetActive(false);
            // Freeze all input consumers as well. A disabled input reader can retain the last pressed flag.
            Suspend(hero.GetComponent<PlayerInputHandler>());
            Suspend(hero.GetComponent<GrapplingHookController>());
            Suspend(hero.GetComponent<SekiroLike.NPC.PlayerInteraction>());
            Suspend(hero.GetComponent<PlayerPierceCounter>());
            Suspend(hero.GetComponent<PlayerSpecialDefense>());
            Suspend(hero.GetComponent<SekiroLike.Inventory.PlayerInventory>());
            Suspend(hero.GetComponent<SekiroLike.Weapons.PlayerWeaponController>());
            Suspend(hero.GetComponent<SekiroLike.Skills.PlayerSkillTree>());
            Suspend(hero.GetComponent<PlayerMovement>());
            Suspend(hero.GetComponent<PlayerCombat>());
            Suspend(hero.GetComponent<LockOnController>());
            Suspend(boss.GetComponent<BossEnemyAI>());
            Suspend(boss.GetComponent<PierceAttackWarningUI>());
        }

        void Perform(Combatant actor, bool opening, float seconds)
        {
            var bridge = actor.GetComponent<CharacterAnimatorBridge>();
            if (!bridge || !bridge.animator) return;
            var animator = bridge.animator;
            var role = settings.For(animator);
            var clip = opening ? role?.challenge : role?.victory;
            if (!clip) return;
            Suspend(bridge);
            performance = PlayableGraph.Create("Duel performance");
            performance.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);
            var player = AnimationClipPlayable.Create(performance,clip);
            player.SetApplyFootIK(false);
            player.SetSpeed(clip.length / Mathf.Max(.1f,seconds));
            AnimationPlayableOutput.Create(performance,"Performance",animator).SetSourcePlayable(player);
            performance.Play();
        }

        void Release()
        {
            if (performance.IsValid()) performance.Destroy();
            foreach (var component in suspended)
                if (component) component.enabled = true;
            suspended.Clear();
            shots.Restore();
            hud.SetActive(hudVisible);
            music.Stop();
        }

        public void End(bool won, bool practice, string heading, Action completed)
        {
            if (Current == Phase.Intro) Release();
            SuspendCombat();
            // Disabling a MonoBehaviour alone does not stop an attack coroutine already in progress.
            foreach (var component in suspended)
                if (component is MonoBehaviour script) script.StopAllCoroutines();
            var victor = won ? hero : boss;
            var fallen = won ? boss : hero;
            victor.SetInvulnerable(true);
            victor.IsBlocking = false;
            var animator = fallen.GetComponent<CharacterAnimatorBridge>();
            if (animator && animator.animator) animator.animator.speed = .68f;
            shots.Finish(victor.transform, fallen.transform);
            titles.Result(heading,settings.Subtitle(won,practice,commander),won ? settings.victoryColor : settings.defeatColor);
            returnToCampaign = completed;
            StartShot(Phase.Result, settings.resultSeconds, won ? settings.victory : settings.defeat);
        }

        public void Retreat()
        {
            if (Current == Phase.Fighting) SuspendCombat();
            Current = Phase.Leaving;
            music.Stop();
            enabled = false;
        }

        public void Skip()
        {
            if (Current == Phase.Intro)
            {
                Release();
                Current = Phase.Fighting;
                enabled = false;
            }
            else if (Current == Phase.Result)
            {
                Current = Phase.Leaving;
                music.Stop();
                var completed = returnToCampaign;
                returnToCampaign = null;
                completed?.Invoke();
            }
        }

        void LateUpdate()
        {
            if (Current == Phase.Leaving || Current == Phase.Fighting) return;
            elapsed += Mathf.Min(.1f, Time.unscaledDeltaTime);
            Progress = Mathf.Clamp01(elapsed/duration);
            if (Progress >= 1 || Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.startButton.wasPressedThisFrame == true)
            {
                Skip();
                return;
            }
            bool opening = Current == Phase.Intro;
            if (!performed && Progress >= .29f)
            {
                performed = true;
                Perform(opening || hero.IsDead ? boss : hero, opening, duration * (opening ? .50f : .75f));
            }
            if (opening && Progress >= .79f && performance.IsValid()) performance.Destroy();
            if (opening) shots.Opening(Progress);
            else shots.Closing(Progress);
            music.volume = settings.volume * Mathf.Clamp01((1-Progress)*8);
        }

        void OnGUI() => titles.Draw(Progress, Current == Phase.Intro, Current == Phase.Leaving);

        void OnDestroy()
        {
            titles.Dispose();
            if (performance.IsValid()) performance.Destroy();
        }
    }
}
