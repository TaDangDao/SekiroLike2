using System.Linq;
using NUnit.Framework;
using SekiroLike.Campaign;
using SekiroLike.Combat;
using SekiroLike.Core;
using SekiroLike.Strategy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SekiroLike.EditorTools
{
    public sealed class CampaignRegressionTests
    {
        const string Campaign = "Assets/_Game/Scenes/SekiroLike_StrategyCampaign.unity";
        const string Combat = "Assets/_Game/Scenes/SekiroLike_CombatPrototype.unity";

        static T[] Components<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        [Test]
        public void BuildStartsInCampaignAndIncludesCombat()
        {
            var paths = EditorBuildSettings.scenes.Where(entry => entry.enabled).Select(entry => entry.path).ToArray();
            Assert.AreEqual(Campaign, paths.First());
            CollectionAssert.Contains(paths, Combat);
        }

        [Test]
        public void BakedBattlefieldsHaveBothDetailLevelsAndEveryRegionTexture()
        {
            var court = Resources.Load<GameObject>("Baked/Courtyard");
            Assert.AreEqual(12, court.GetComponentsInChildren<BoxCollider>().Length);
            Assert.IsNotNull(Resources.Load<GameObject>("Baked/Gate"));
            var board = Resources.Load<GameObject>("Baked/Valley").GetComponent<ValleyBoard>();
            Assert.IsNotNull(board.overlay);
            Assert.IsNotNull(board.ground.sharedMaterial.GetTexture("_BaseMap"));
            long near = 0, far = 0;
            for (int i = 0; i < ValleyBoard.Count; i++)
            {
                if (!board.chunks[i]) continue;
                Assert.AreEqual(board.near[i], board.chunks[i].sharedMesh);
                near += board.near[i].GetIndexCount(0);
                far += board.far[i].GetIndexCount(0);
            }
            Assert.Greater(far, 0);
            Assert.Less(far, near);
            var scene = EditorSceneManager.OpenPreviewScene(Campaign);
            try
            {
                var flow = Components<CampaignGameFlowController>(scene).Single();
                foreach (var r in flow.regions)
                    Assert.IsNotNull(Resources.Load<Texture2D>("Baked/Terrain/" + r.regionId), r.regionId);
                var slots = flow.regionDetailMap.buildSlots.Where(slot => slot != null).ToArray();
                Assert.AreEqual(slots.Length, slots.Select(slot =>
                    (ValleyBoard.Index(slot.mapCoordinate), ValleyBoard.Bit(slot.mapCoordinate))).Distinct().Count());
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void MapCoversEveryPlayableCellOnce()
        {
            var scene = EditorSceneManager.OpenPreviewScene(Campaign);
            try
            {
                var flow = Components<CampaignGameFlowController>(scene).Single();
                Assert.IsTrue(flow.loadCombatInSeparateScene && flow.sceneTransition != null);
                var board = flow.regionDetailMap;
                var cells = flow.regions.SelectMany(region => region.provinceCells).ToArray();
                Assert.AreEqual(8, flow.regions.Length);
                Assert.AreEqual(317, cells.Length);
                CollectionAssert.AllItemsAreUnique(cells);
                CollectionAssert.AreEquivalent(board.buildSlots.Select(slot => slot.mapCoordinate)
                    .Except(board.obstacleCells).ToArray(), cells);
                Assert.AreEqual(1, board.buildSlots.Select(slot => slot.renderers[0].sharedMaterial).Distinct().Count());
                Assert.AreEqual(1, board.buildSlots.Select(slot => slot.GetComponent<MeshFilter>().sharedMesh).Distinct().Count());
                Assert.IsTrue(flow.regions.Single(region => region.regionId == "iron_gate").siegeEncounter != null);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void CombatHasAnArenaAndEffectsWithoutTheStrategyBoard()
        {
            var scene = EditorSceneManager.OpenPreviewScene(Combat);
            try
            {
                var combat = Components<CombatSceneController>(scene).Single();
                Assert.AreEqual("Boss_IronGateDaigo", combat.arenaBoss.name);
                Assert.IsTrue(combat.inventory && combat.gameplayCamera && combat.combatHudRoot);
                Assert.IsEmpty(Components<CampaignGameFlowController>(scene));
                Assert.IsEmpty(Components<Strategy.HexBuildSlot>(scene));
                var effects = Components<CombatVfxService>(scene).Single();
                foreach (var pool in new[] { effects.hitPool, effects.blockedPool, effects.deflectPool, effects.parryPool, effects.killPool })
                    Assert.IsTrue(pool && pool.prefab);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void DuelCinematicsCoverEveryCommanderAndThePlayer()
        {
            var data = Resources.Load<DuelPresentation>("DuelPresentation");
            Assert.IsNotNull(data);
            Assert.IsTrue(data.victory && data.defeat && data.entrance);
            var scene = EditorSceneManager.OpenPreviewScene(Combat);
            var campaign = EditorSceneManager.OpenPreviewScene(Campaign);
            try
            {
                var names = Components<CampaignGameFlowController>(campaign).Single().regions
                    .Where(r => r.HasCombatChallenge).Select(r => CampaignFront.Commander(r.regionId)).ToArray();
                Assert.AreEqual(7, names.Length);
                CollectionAssert.AreEquivalent(names, data.introductions.Select(i => CampaignFront.Commander(i.region)));
                var actors = Components<CharacterAnimatorBridge>(scene)
                    .Where(actor => actor.name == "Player" || names.Contains(actor.name)).ToArray();
                Assert.AreEqual(names.Length + 1, actors.Length);
                foreach (var actor in actors)
                {
                    var role = data.For(actor.animator);
                    Assert.IsNotNull(role,actor.name);
                    Assert.IsTrue(role.challenge && role.victory,actor.name);
                    Assert.IsTrue(role.challenge.isHumanMotion && role.victory.isHumanMotion,actor.name);
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(campaign);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void DuelTitlesAreIndependentOfTheOutcomeAndMode()
        {
            var data = ScriptableObject.CreateInstance<DuelPresentation>();
            try
            {
                data.victoryTitle = "A";
                data.defeatTitle = "B";
                data.practiceVictoryTitle = "C";
                data.practiceDefeatTitle = "D";
                Assert.AreEqual("A",data.Title(true,false));
                Assert.AreEqual("B",data.Title(false,false));
                Assert.AreEqual("C",data.Title(true,true));
                Assert.AreEqual("D",data.Title(false,true));
                data.practiceLine = "{boss}!";
                Assert.AreEqual("Aya!",data.Subtitle(true,true,"Aya"));
                data.defeatTitle = "  ";
                Assert.IsNotEmpty(data.Title(false,false).Trim());
            }
            finally { Object.DestroyImmediate(data); }
        }

        [Test]
        public void NewGameHasOneCapitalAndSevenUniqueDuels()
        {
            var strategy = EditorSceneManager.OpenPreviewScene(Campaign);
            var battle = EditorSceneManager.OpenPreviewScene(Combat);
            try
            {
                var regions = Components<CampaignGameFlowController>(strategy).Single().regions;
                Assert.AreEqual(CampaignFront.Capital, regions.Single(r => r.IsPlayerOwned).regionId);
                var commanders = regions.Where(r => r.HasCombatChallenge)
                    .Select(r => CampaignFront.Commander(r.regionId)).ToArray();
                Assert.AreEqual(7, commanders.Length);
                CollectionAssert.AllItemsAreUnique(commanders);
                CollectionAssert.IsSubsetOf(commanders, Components<AI.BossEnemyAI>(battle).Select(ai => ai.name).ToArray());
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(battle);
                EditorSceneManager.ClosePreviewScene(strategy);
            }
        }

        [Test]
        public void TrainingHistorySurvivesLosingAndRecapturingARegion()
        {
            var front = new CampaignFront();
            Assert.IsFalse(front.CanPractice("iron_gate"));
            front.Capture("iron_gate", "Iron Gate");
            front.Resolve(false, "Iron Gate");
            var restored = JsonUtility.FromJson<CampaignFront>(JsonUtility.ToJson(front));
            Assert.IsTrue(restored.CanPractice("iron_gate"));
            Assert.IsFalse(restored.CanPractice("western_forest"));
            restored.Capture("iron_gate", "Iron Gate");
            CollectionAssert.AreEqual(new[] { "iron_gate" }, restored.defeated);
            Assert.IsFalse(new CampaignFront().CanPractice("iron_gate"));
        }

        [Test]
        public void OldSaveCanRegisterOwnedCommandersWithoutRewardsOrInvasionChanges()
        {
            var front = JsonUtility.FromJson<CampaignFront>("{\"nextAttack\":42}");
            front.RememberVictory(CampaignFront.Capital);
            front.RememberVictory("unknown");
            front.RememberVictory("frost_pass");
            CollectionAssert.AreEqual(new[] { "frost_pass" }, front.defeated);
            Assert.AreEqual(42f, front.nextAttack);
            Assert.IsTrue(string.IsNullOrEmpty(front.recent));
            Assert.IsTrue(string.IsNullOrEmpty(front.report));
        }

        [Test]
        public void InvasionsSkipCapitalAndPersistUntilResolution()
        {
            var scene = EditorSceneManager.OpenPreviewScene(Campaign);
            var rng = Random.state;
            try
            {
                var regions = Components<CampaignGameFlowController>(scene).Single().regions;
                var front = new CampaignFront();
                Assert.IsFalse(front.Tick(500, regions));
                var forest = regions.Single(r => r.regionId == "western_forest");
                forest.SetOwner(Team.Player, false);
                front.Capture(forest.regionId, forest.displayName);
                Assert.IsTrue(front.Tick(62, regions));
                Assert.AreEqual(forest.regionId, front.target);
                Assert.IsFalse(front.Tick(5, regions));
                var restored = JsonUtility.FromJson<CampaignFront>(JsonUtility.ToJson(front));
                Assert.AreEqual(115f, restored.remaining);
                Assert.IsTrue(restored.Tick(116, regions));
                restored.Resolve(false, forest.displayName);
                Assert.IsFalse(restored.UnderAttack);
                Assert.AreEqual(0, restored.victories);
                Assert.IsTrue(restored.Tick(200, regions));
                restored.Resolve(true, forest.displayName);
                Assert.AreEqual(1, restored.victories);
            }
            finally
            {
                Random.state = rng;
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void BattleHasMixedForcesAndTwoValidBases()
        {
            var scene = EditorSceneManager.OpenPreviewScene(Campaign);
            try
            {
                var flow = Components<CampaignGameFlowController>(scene).Single();
                var raid = Components<Strategy.RaidSpawner>(scene).Single();
                var trainer = flow.barracks.First();
                var roles = trainer.units.Select(u => u.role).Distinct().ToArray();
                Assert.AreEqual(3, roles.Length);
                Assert.IsTrue(raid.archerDefinition.isRanged && raid.archerPool && raid.projectilePool);
                Assert.AreEqual(Team.Enemy, raid.enemyKeep.ownerTeam);
                Assert.AreEqual(Team.Player, raid.townHall.ownerTeam);
                foreach (var pool in trainer.unitPools)
                {
                    var animator = pool.prefab.GetComponentInChildren<Animator>(true);
                    Assert.IsTrue(animator && animator.runtimeAnimatorController && animator.avatar);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void LimitedPoolReusesReturnedUnitAndRejectsOverflow()
        {
            var root = new GameObject("Pool test");
            var pool = root.AddComponent<PrefabPool>();
            pool.prefab = new GameObject("Unit test");
            pool.initialSize = 1;
            GameObject first = null;
            GameObject extra = null;
            GameObject reused = null;
            try
            {
                Assert.AreEqual(1, pool.Capacity);
                first = pool.Rent(Vector3.zero, Quaternion.identity);
                Assert.IsTrue(first && first.activeSelf);
                extra = pool.Rent(Vector3.zero, Quaternion.identity);
                Assert.IsNull(extra);
                pool.Return(first);
                reused = pool.Rent(Vector3.right, Quaternion.identity);
                Assert.AreSame(first, reused);
                Assert.AreEqual(Vector3.right, reused.transform.position);
            }
            finally
            {
                if (first) Object.DestroyImmediate(first);
                if (extra) Object.DestroyImmediate(extra);
                if (reused) Object.DestroyImmediate(reused);
                Object.DestroyImmediate(pool.prefab);
                Object.DestroyImmediate(root);
            }
        }
    }
}
