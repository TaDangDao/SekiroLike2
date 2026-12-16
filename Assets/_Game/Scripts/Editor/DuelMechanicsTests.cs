using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SekiroLike.AI;
using SekiroLike.Campaign;
using SekiroLike.Core;
using SekiroLike.Player;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SekiroLike.EditorTools
{
    public sealed class DuelMechanicsTests
    {
        const string Combat = "Assets/_Game/Scenes/SekiroLike_CombatPrototype.unity";

        [Test]
        public void CommanderLooksAndBreakRulesCoverTheEntireCampaign()
        {
            var roster=Resources.Load<DuelBossRoster>("DuelBossRoster");
            var regions=Resources.Load<DuelPresentation>("DuelPresentation").introductions.Select(i=>i.region);
            CollectionAssert.AreEquivalent(regions,roster.commanders.Select(c=>c.region));
            Assert.AreEqual(7,roster.commanders.Select(c=>c.hair).Distinct().Count());
            foreach(var c in roster.commanders)
            {
                Assert.IsTrue(c.head && c.hair && c.eyes && c.mouth,c.region);
                Assert.Greater(c.scale,0,c.region);
                Assert.Greater(c.breakSeconds,0,c.region);
                Assert.That(c.BreakDamage(200),Is.InRange(1,200),c.region);
            }
            Assert.IsTrue(Resources.Load<Shader>("DuelForecast").isSupported);
        }

        [TestCase(284,40,114)]
        [TestCase(230,100,230)]
        [TestCase(317,35,111)]
        [TestCase(223,50,112)]
        public void BreakStrikesRoundUpOnceFromMaximumHealth(int health,int percent,int loss)
        {
            var c=new DuelBossRoster.Commander { breakPercent=percent };
            Assert.AreEqual(loss,c.BreakDamage(health));
        }

        [Test]
        public void LatePhaseKeepsReactableBeatsAndADelayedFinisher()
        {
            var moves=DuelMove.Create("eastern_shoals",System.Array.Empty<BossEnemyAI.AttackPattern>());
            var volley=moves.Single(m=>m.Pattern.comboHits==5);
            Assert.GreaterOrEqual(volley.Preparation(0,3),.55f);
            Assert.GreaterOrEqual(volley.Preparation(1,3),.4f);
            Assert.Greater(volley.Preparation(4,3),volley.Preparation(3,3));
            Assert.Less(volley.Preparation(1,3),volley.Preparation(1,1));
            var thrust=DuelMove.Create("storm_highlands",System.Array.Empty<BossEnemyAI.AttackPattern>()).First();
            Assert.AreEqual("W + SPACE",thrust.Cue);
            Assert.Greater(thrust.FacingDot,moves.Single(m=>m.Style==DuelStyle.Flank).FacingDot);
        }

        [Test]
        public void EveryRegionHasItsOwnBakedDuelArena()
        {
            var intros=Resources.Load<DuelPresentation>("DuelPresentation").introductions;
            var courts=intros.Select(entry=>DuelArena.Load(entry.region)).ToArray();
            Assert.AreEqual(7,courts.Distinct().Count());
            var others=courts.Where(p=>p.name!="Courtyard").Select(p=>p.GetComponent<DuelArena>()).ToArray();
            Assert.AreEqual(6,others.Length);
            Assert.IsTrue(others.All(p=>p && p.sky && p.sky.shader.isSupported));
            Assert.AreEqual(6,others.Select(p=>p.sky).Distinct().Count());
            Assert.AreEqual(6,others.Select(p=>p.GetComponent<MeshFilter>().sharedMesh).Distinct().Count());
            foreach(var court in others)
            {
                var mesh=court.GetComponent<MeshFilter>().sharedMesh;
                Assert.IsTrue(mesh && mesh.vertexCount>0 && mesh.vertexCount<65536,court.name);
                Assert.IsTrue(court.GetComponent<MeshRenderer>().sharedMaterial.shader.isSupported,court.name);
                var floor=court.GetComponent<BoxCollider>();
                Assert.AreEqual(0f,floor.center.y+floor.size.y*.5f,.001f,court.name);
                Assert.GreaterOrEqual(Mathf.Min(floor.size.x,floor.size.z),28,court.name);
                Assert.AreEqual(12,court.GetComponentsInChildren<BoxCollider>().Count(c=>c!=floor),court.name);
            }
        }

        [Test]
        public void SevenCommandersKeepTheirAuthoredAttacksAndUnlockFiveMore()
        {
            var scene = EditorSceneManager.OpenPreviewScene(Combat);
            try
            {
                var bosses = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<BossEnemyAI>(true)).ToArray();
                var intros = Resources.Load<DuelPresentation>("DuelPresentation").introductions;
                Assert.AreEqual(7,intros.Length);
                var initialize = typeof(BossEnemyAI).GetMethod("EnsureDefaultPatterns", BindingFlags.Instance | BindingFlags.NonPublic);
                foreach (var intro in intros)
                {
                    var boss = bosses.Single(b => b.name == CampaignFront.Commander(intro.region));
                    var authored = boss.patterns;
                    Assert.AreEqual(4,authored.Length,boss.name);
                    initialize.Invoke(boss,null);
                    Assert.AreSame(authored,boss.patterns,boss.name);
                    var moves = DuelMove.Create(intro.region,boss.patterns);
                    Assert.AreEqual(9,moves.Length,boss.name);
                    CollectionAssert.AreEqual(authored,moves.Take(4).Select(m => m.Pattern));
                    CollectionAssert.AreEquivalent(new[]{1,1,2,2,3},moves.Skip(4).Select(m => m.Pattern.minPhase));
                    Assert.AreEqual(9,moves.Select(m => m.Label).Distinct().Count(),boss.name);
                    Assert.IsTrue(moves.Any(m => m.Issen && m.Pattern.minPhase == 1),boss.name);
                    Assert.IsTrue(moves.All(m => m.Reach > 0 && m.Pattern.comboHits >= 1 && m.Hint.Length > 0),boss.name);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void EveryDuelActorHasNinePlayableMotions()
        {
            var scene = EditorSceneManager.OpenPreviewScene(Combat);
            try
            {
                var names = Resources.Load<DuelPresentation>("DuelPresentation").introductions
                    .Select(entry => CampaignFront.Commander(entry.region)).ToList();
                names.Add("Player");
                var actors = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<CharacterAnimatorBridge>(true))
                    .Where(actor => names.Contains(actor.name)).ToArray();
                CollectionAssert.AreEquivalent(names,actors.Select(actor => actor.name));
                foreach (var actor in actors)
                {
                    var controller = (AnimatorController)actor.animator.runtimeAnimatorController;
                    var states = controller.layers[0].stateMachine.states.Select(child => child.state);
                    foreach (string suffix in new[]{"Left","Right","Back","Rush","Leap","Quick","Cross","Heavy","Finish"})
                    {
                        var state = states.Single(s => s.name == "Duel"+suffix);
                        Assert.IsTrue(state.motion is AnimationClip clip && clip.isHumanMotion && state.speed > 0,actor.name);
                    }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void CommittedAimAllowsSidestepsAndEscapingTheCircle()
        {
            var moves = DuelMove.Create("eastern_shoals",System.Array.Empty<BossEnemyAI.AttackPattern>());
            var shot = moves.First(m => m.Style == DuelStyle.Shot);
            var blast = moves.First(m => m.Style == DuelStyle.Blast);
            var mark = Vector3.forward*10;
            Assert.IsTrue(shot.Covers(Vector3.zero,Vector3.forward,mark,mark));
            Assert.IsFalse(shot.Covers(Vector3.zero,Vector3.forward,mark,-mark));
            Assert.IsFalse(shot.Covers(Vector3.zero,Vector3.forward,mark,mark+Vector3.right*2));
            Assert.IsFalse(shot.Covers(Vector3.zero,Vector3.forward,mark,Vector3.forward*(shot.Reach+1)));
            Assert.IsTrue(blast.Covers(Vector3.zero,Vector3.forward,mark,mark));
            Assert.IsFalse(blast.Covers(Vector3.zero,Vector3.forward,mark,mark+Vector3.right*(blast.Radius+.1f)));
            Assert.IsTrue(shot.Issen);
            Assert.IsFalse(blast.Issen);
        }

        [Test]
        public void SweepsBypassGuardWithoutChangingTheOriginalPattern()
        {
            var original = new BossEnemyAI.AttackPattern { name = "Hooking Sweep", canBeParried = true };
            var sweep = DuelMove.Create("storm_highlands",new[]{original})[0];
            Assert.IsTrue(original.canBeParried);
            Assert.IsFalse(sweep.Guardable);
            Assert.IsFalse(sweep.Issen);
            Assert.IsTrue(sweep.Covers(Vector3.zero,Vector3.forward,Vector3.forward,Vector3.back));
        }

        [TestCase(PlayerCombat.IssenWindow)]
        [TestCase(PlayerCombat.ReflexWindow)]
        public void PrecisionWindowsIncludeContactAndExcludeEarlyOrLateInput(float window)
        {
            Assert.IsTrue(PlayerCombat.InWindow(0,window));
            Assert.IsTrue(PlayerCombat.InWindow(window,window));
            Assert.IsFalse(PlayerCombat.InWindow(window+.001f,window));
            Assert.IsFalse(PlayerCombat.InWindow(-.001f,window));
        }
    }
}
