using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SekiroLike.EditorTools
{
    public sealed class HeroAppearanceTests
    {
        // A commander may start inactive. Check only the hierarchy inside its own model.
        static bool Visible(Renderer part, Transform model)
        {
            if (!part.enabled) return false;
            for (var t = part.transform; t != model; t = t.parent)
                if (!t.gameObject.activeSelf) return false;
            return true;
        }

        static void Verify(Transform model, int rightCount, int leftCount)
        {
            var parts = model.GetComponentsInChildren<Renderer>(true).Where(r => Visible(r, model)).ToArray();
            var bones = model.GetComponentsInChildren<Transform>(true);
            int Count(string socket)
            {
                var bone = bones.Single(t => t.name == socket);
                return parts.Count(r => r.transform.IsChildOf(bone));
            }
            Assert.AreEqual(rightCount, Count("weapon_r"), model.name);
            Assert.AreEqual(leftCount, Count("weapon_l"), model.name);
            Assert.AreEqual(1, parts.Count(r => r.name.StartsWith("Body")), model.name);
            Assert.AreEqual(1, parts.Count(r => r.name.StartsWith("Eye") && !r.name.StartsWith("Eyebrow")), model.name);
            Assert.AreEqual(1, parts.Count(r => r.name.StartsWith("Mouth")), model.name);
            foreach (var part in parts)
            {
                var label = model.name + "/" + part.name;
                Assert.IsNotNull(part.sharedMaterial, label);
                Assert.AreEqual("Albedo", part.sharedMaterial.mainTexture?.name, label);
                if (part.transform.parent.name == "head")
                    Assert.Less(Quaternion.Angle(part.transform.localRotation, Quaternion.Euler(90,270,0)), .1f, label);
            }
        }

        [TestCase("ArmyUnit", 1, 1)]
        [TestCase("ArmyUnit_Yari", 1, 0)]
        [TestCase("ArmyUnit_Yumi", 0, 1)]
        public void SoldierHasOnlyItsAssignedEquipment(string asset, int rightCount, int leftCount)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Strategy/" + asset + ".prefab");
            Verify(prefab.transform.Find("SoldierVisual/HeroModel"), rightCount, leftCount);
        }

        [TestCase("SekiroLike_CombatPrototype")]
        [TestCase("SekiroLike_StrategyCampaign")]
        public void CharacterPartsAreReadyBeforePlay(string sceneName)
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/_Game/Scenes/" + sceneName + ".unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                var player = roots.SelectMany(r => r.GetComponentsInChildren<Weapons.PlayerWeaponController>(true)).Single();
                Assert.AreEqual("Albedo", player.equipmentMaterial?.mainTexture?.name);
                var actors = roots.SelectMany(r => r.GetComponentsInChildren<Animator>(true))
                    .Where(a => a.name.EndsWith("_Model3D")).ToArray();
                Assert.IsNotEmpty(actors);
                foreach (var actor in actors)
                {
                    bool bow = actor.name.StartsWith("Boss_CraneArcherMina");
                    bool pair = actor.name.StartsWith("Boss_TwinFangAya") || actor.name.StartsWith("Boss_IronGateDaigo");
                    bool armed = actor.GetComponentInParent<AI.BossEnemyAI>(true) || actor.GetComponentInParent<AI.BaseEnemyAI>(true);
                    Verify(actor.transform, armed && !bow ? 1 : 0, bow || pair ? 1 : 0);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
