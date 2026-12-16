using System.IO;
using System.Linq;
using SekiroLike.AI;
using SekiroLike.CameraSystem;
using SekiroLike.Campaign;
using SekiroLike.Combat;
using SekiroLike.Core;
using SekiroLike.Environment;
using SekiroLike.Inventory;
using SekiroLike.NPC;
using SekiroLike.Player;
using SekiroLike.Skills;
using SekiroLike.Weapons;
using SekiroLike.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SekiroLike.EditorTools
{
    // PrototypeSceneBuilder creates a playable combat test scene using only project-local primitive assets.
    public static class PrototypeSceneBuilder
    {
        const string Root = "Assets/_Game";
        const string ScenePath = Root + "/Scenes/SekiroLike_CombatPrototype.unity";
        const string StrategyScenePath = Root + "/Scenes/SekiroLike_StrategyCampaign.unity";
        const string HeroBodyPath = "Assets/Model3D/Heroes/Mesh/AllBodiesCloaks.fbx";
        const string HeroAvatarPath = "Assets/Model3D/Heroes/Animation/SwordAndShield/Idle_Battle_SwordAndShiled.fbx";
        const string OneHandSwordPath = "Assets/Model3D/Heroes/Mesh/Weapons/OHS12_Sword.fbx";
        const string TwoHandSwordPath = "Assets/Model3D/Heroes/Mesh/Weapons/THS03_Sword.fbx";
        const string SpearPath = "Assets/Model3D/Heroes/Mesh/Weapons/Spear03.fbx";
        const string BowPath = "Assets/Model3D/Heroes/Mesh/Weapons/BowsSkinnedMesh.fbx";
        const string WandPath = "Assets/Model3D/Heroes/Mesh/Weapons/Wand04.fbx";
        const string DualSwordPath = "Assets/Model3D/Heroes/Mesh/Weapons/OHS15_Sword.fbx";
        const string ShieldPath = "Assets/Model3D/Heroes/Mesh/Weapons/Shield08.fbx";
        const string AxePath = "Assets/Model3D/Heroes/Mesh/Weapons/OHS13_Axe.fbx";
        const string HammerPath = "Assets/Model3D/Heroes/Mesh/Weapons/OHS14_Hammer.fbx";
        const string PlayerHeadPath = "Assets/Model3D/Heroes/Mesh/HeadParts/Head01_Male.fbx";
        const string EnemyHeadPath = "Assets/Model3D/Heroes/Mesh/HeadParts/Head04_Grey.fbx";
        const string BossHeadPath = "Assets/Model3D/Heroes/Mesh/HeadParts/Head03_Red.fbx";
        const string PlayerHairPath = "Assets/Model3D/Heroes/Mesh/HeadParts/Hair04.fbx";
        const string EnemyHairPath = "Assets/Model3D/Heroes/Mesh/HeadParts/Hat03.fbx";
        const string BossHairPath = "Assets/Model3D/Heroes/Mesh/HeadParts/HeadArmor04.fbx";
        const string NpcHeadPath = "Assets/Model3D/Heroes/Mesh/HeadParts/Head02_Female.fbx";
        const string NpcHairPath = "Assets/Model3D/Heroes/Mesh/HeadParts/Hair08.fbx";
        const string HeroAlbedoPath = "Assets/Model3D/Heroes/Texture/DefaultPBR/Albedo.png";

        [MenuItem("SekiroLike/Build Combat Prototype Scene")]
        public static void BuildScene()
        {
            // BuildScene is the editor entry point; it creates materials, controllers, gameplay actors, UI, prefabs, and the scene asset.
            EnsureFolders();

            Material playerMaterial = CreateCharacterMaterial("MAT_PlayerPrototype", new Color(0.75f, 0.88f, 1f));
            Material enemyMaterial = CreateCharacterMaterial("MAT_EnemyPrototype", new Color(1f, 0.68f, 0.62f));
            Material bossMaterial = CreateCharacterMaterial("MAT_BossPrototype", new Color(0.9f, 0.68f, 1f));
            Material arenaMaterial = CreateMaterial("MAT_ArenaPrototype", new Color(0.34f, 0.37f, 0.34f));
            Material stoneMaterial = CreateMaterial("MAT_StonePrototype", new Color(0.42f, 0.44f, 0.42f));
            Material woodMaterial = CreateMaterial("MAT_WoodPrototype", new Color(0.45f, 0.28f, 0.16f));
            Material grassMaterial = CreateMaterial("MAT_MossGrassPrototype", new Color(0.18f, 0.42f, 0.22f));
            Material autumnMaterial = CreateMaterial("MAT_AutumnLeafPrototype", new Color(0.72f, 0.18f, 0.12f));
            Material shrineMaterial = CreateMaterial("MAT_ShrineVermilionPrototype", new Color(0.62f, 0.08f, 0.06f));
            Material roofMaterial = CreateMaterial("MAT_DarkRoofPrototype", new Color(0.08f, 0.1f, 0.13f));
            Material indoorFloorMaterial = CreateMaterial("MAT_IndoorTatamiPrototype", new Color(0.48f, 0.54f, 0.32f));
            Material goldMaterial = CreateMaterial("MAT_BellGoldPrototype", new Color(0.95f, 0.64f, 0.18f));
            Material tealMaterial = CreateMaterial("MAT_TealSpiritPrototype", new Color(0.04f, 0.72f, 0.64f));
            Material violetMaterial = CreateMaterial("MAT_VioletSpiritPrototype", new Color(0.46f, 0.18f, 0.82f));
            Material waterMaterial = CreateTransparentMaterial("MAT_WaterPrototype", new Color(0.05f, 0.42f, 0.85f, 0.42f));
            Material grappleMaterial = CreateMaterial("MAT_GrapplePoint", new Color(0.1f, 0.9f, 0.95f));
            Material hitboxMaterial = CreateMaterial("MAT_HitboxDebug", new Color(1f, 0.86f, 0.12f, 0.35f));
            Material fastTravelMaterial = CreateMaterial("MAT_FastTravelIdol", new Color(0.25f, 0.85f, 1f));
            Material abyssMaterial = CreateTransparentMaterial("MAT_AbyssWarning", new Color(0.01f, 0.01f, 0.04f, 0.55f));
            Material gateMaterial = CreateTransparentMaterial("MAT_BossGate", new Color(0.9f, 0.15f, 0.1f, 0.48f));
            RuntimeAnimatorController singleSwordController = CreateSingleSwordController();
            RuntimeAnimatorController bossController = CreateTwoHandSwordController();
            RuntimeAnimatorController spearController = CreateSpearController();
            RuntimeAnimatorController doubleSwordController = CreateDoubleSwordController();
            RuntimeAnimatorController bowController = CreateBowController();
            RuntimeAnimatorController wandController = CreateMagicWandController();
            RuntimeAnimatorController shieldController = CreateSwordAndShieldController();
            RuntimeAnimatorController npcController = CreateNoWeaponController();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject arena = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arena.name = "Area1_Foundation";
            arena.transform.position = new Vector3(0f, -0.5f, -5f);
            arena.transform.localScale = new Vector3(78f, 1f, 78f);
            ApplyMaterial(arena, arenaMaterial);

            CreateLargeMap(stoneMaterial, woodMaterial, waterMaterial, grassMaterial, autumnMaterial, shrineMaterial, roofMaterial, indoorFloorMaterial, goldMaterial);
            CreateAbyssLayout(abyssMaterial);

            GameObject player = CreatePlayer(playerMaterial, hitboxMaterial, singleSwordController);
            ConfigurePlayerWeapons(player, singleSwordController, bossController, spearController, doubleSwordController);
            GameObject baseEnemy = CreateEnemy("BaseEnemy", new Vector3(0f, 0f, 8f), enemyMaterial, hitboxMaterial, singleSwordController);
            GameObject canalEnemy = CreateEnemy("CanalGuard", new Vector3(-31f, 0f, 20f), enemyMaterial, hitboxMaterial, singleSwordController);
            GameObject gateEnemy = CreateEnemy("GateDuelist", new Vector3(28f, 0.9f, 14f), enemyMaterial, hitboxMaterial, singleSwordController);
            GameObject shrineEnemy = CreateEnemy("ShrineWatcher", new Vector3(-19f, 0.9f, -13f), enemyMaterial, hitboxMaterial, singleSwordController);
            GameObject bossEnemy = CreateBoss("BossEnemy", new Vector3(0f, -17.8f, 100f), bossMaterial, hitboxMaterial, bossController);
            BossEnemyAI[] variantBosses = CreateAdditionalBosses(
                hitboxMaterial,
                spearController,
                doubleSwordController,
                bowController,
                wandController,
                shieldController,
                singleSwordController,
                bossController,
                tealMaterial,
                violetMaterial,
                goldMaterial,
                autumnMaterial,
                shrineMaterial,
                bossMaterial);
            CreateNpc("Old Sculptor", new Vector3(-10f, 0f, -8f), npcController, "Body05", "Cloak01", new[]
            {
                "Chuoi chuong chet duoi da rung trong dem con tro ve. Moi lan no ngan, mot linh hon lai quen ten minh.",
                "Kurotsume la nguoi thua ke cuoi cung cua Kaigan Hollow. Hien gio mau cua han goi set va nuoc den.",
                "Neu chi do don, posture cua con se vo. Hay bam dung khoanh khac de parry hoac deflect."
            }, "Nguoi duc chuong luu vong");
            CreateNpc("Wandering Healer", new Vector3(-18f, 0f, 13f), npcController, "Body12", "Cloak02", new[]
            {
                "Nuoc duoi thung lung khong phai nuoc mua. No la ky uc cua nhung ke da chet nhung chua duoc dat ten.",
                "Neu roi xuong kenh sau, hay binh tinh boi: Space de noi len, K de lan xuong.",
                "Ke dich mat posture se lo ra khoang trong. Khi do mot don quyet dinh co the ket thuc tran dau."
            }, "Y si nho loi the");
            CreateNpc("Gate Scout", new Vector3(18f, 0f, -2f), npcController, "Body18", "Cloak03", new[]
            {
                "Cong phia dong da sup. Tu do co the len san chuong noi Kurotsume dang doi.",
                "Khi han giat set, dung do hay parry. Hay nhay len, giu tia set tren nguoi, roi danh tra truoc khi cham dat.",
                "Hay khoa muc tieu bang Q truoc khi giao chien, roi dung Tab neu co nhieu ke dich."
            }, "Trinh sat mat ten");

            BaseEnemyAI baseAI = baseEnemy.GetComponent<BaseEnemyAI>();
            BaseEnemyAI canalAI = canalEnemy.GetComponent<BaseEnemyAI>();
            BaseEnemyAI gateAI = gateEnemy.GetComponent<BaseEnemyAI>();
            BaseEnemyAI shrineAI = shrineEnemy.GetComponent<BaseEnemyAI>();
            BossEnemyAI bossAI = bossEnemy.GetComponent<BossEnemyAI>();
            canalAI.attackIsPierce = true;
            gateAI.attackIsPierce = true;
            baseAI.target = player.transform;
            canalAI.target = player.transform;
            gateAI.target = player.transform;
            shrineAI.target = player.transform;
            bossAI.target = player.transform;
            foreach (BossEnemyAI variantBoss in variantBosses)
            {
                variantBoss.target = player.transform;
            }

            CreateProgressionGate("Gate_Area1_To_Area2", new Vector3(0f, 1.8f, 33f), new Vector3(24f, 3.6f, 1.2f), gateMaterial, new[] { variantBosses[5].GetComponent<Combatant>(), variantBosses[6].GetComponent<Combatant>() });
            CreateProgressionGate("Gate_Area2_To_Area3", new Vector3(42f, 1.8f, 86f), new Vector3(1.2f, 3.6f, 24f), gateMaterial, new[] { variantBosses[0].GetComponent<Combatant>(), variantBosses[2].GetComponent<Combatant>() });
            CreateProgressionGate("Gate_Area3_To_Depths", new Vector3(96f, 1.8f, 105f), new Vector3(18f, 3.6f, 1.2f), gateMaterial, new[] { variantBosses[1].GetComponent<Combatant>(), variantBosses[4].GetComponent<Combatant>() });
            CreateProgressionGate("Gate_Depths_FinalBoss", new Vector3(0f, -15.6f, 88f), new Vector3(18f, 3.6f, 1.2f), gateMaterial, new[] { variantBosses[3].GetComponent<Combatant>() });

            CreateGrapplePoint("GrapplePoint_High", new Vector3(-7f, 5f, 8f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_Gap", new Vector3(7f, 3.2f, -8f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_Combat", new Vector3(2f, 4f, 11f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_Watchtower", new Vector3(-22f, 7f, 28f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_BrokenGate", new Vector3(24f, 5.5f, 20f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_BossLedge", new Vector3(10f, 6.5f, 42f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_ShrineRoof", new Vector3(-18f, 5.4f, -14f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_CanalIsland", new Vector3(-34f, 4.8f, 38f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_OuterWall", new Vector3(34f, 6.2f, 31f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_ArcherCliff", new Vector3(-62f, 8.2f, 14f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_ArchiveRoof", new Vector3(-10f, 8.1f, 82f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_GranaryRoof", new Vector3(54f, 6.3f, -48f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_BellMonastery", new Vector3(-58f, 7.4f, -55f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_Area1ToArea2_Start", new Vector3(-8f, 5.8f, 39f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_Area1ToArea2_Mid", new Vector3(5f, 7.2f, 55f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_Area1ToArea2_End", new Vector3(0f, 5.4f, 70f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_Area2ToArea3_Start", new Vector3(38f, 6.4f, 82f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_Area2ToArea3_Mid", new Vector3(62f, 7.4f, 88f), grappleMaterial);
            CreateGrapplePoint("GrapplePoint_Area2ToArea3_End", new Vector3(82f, 5.8f, 86f), grappleMaterial);

            GameObject cameraObject = CreateCamera(player);
            PlayerMovement movement = player.GetComponent<PlayerMovement>();
            movement.cameraTransform = cameraObject.transform;
            player.GetComponent<LockOnController>().cameraTransform = cameraObject.transform;
            player.GetComponent<GrapplingHookController>().cameraTransform = cameraObject.transform;
            player.GetComponent<PlayerInteraction>().cameraTransform = cameraObject.transform;
            CreateFastTravelNetwork(player, fastTravelMaterial);
            CreateUndergroundTransition(gateMaterial);
            CreateTutorialTriggers();
            CreateItemPickups(stoneMaterial, woodMaterial);

            CreateEnvironmentLighting(goldMaterial);

            GameObject ui = new GameObject("DebugCombatUI");
            DebugCombatUI debugUI = ui.AddComponent<DebugCombatUI>();
            debugUI.player = player.GetComponent<Combatant>();
            debugUI.lockOn = player.GetComponent<LockOnController>();
            debugUI.grapple = player.GetComponent<GrapplingHookController>();
            debugUI.interaction = player.GetComponent<PlayerInteraction>();
            debugUI.movement = player.GetComponent<PlayerMovement>();
            debugUI.inventory = player.GetComponent<PlayerInventory>();
            debugUI.skillTree = player.GetComponent<PlayerSkillTree>();
            debugUI.weaponController = player.GetComponent<PlayerWeaponController>();
            ui.AddComponent<DialogueUI>();
            PlayerProgressionUI progressionUI = ui.AddComponent<PlayerProgressionUI>();
            progressionUI.player = player.GetComponent<Combatant>();
            progressionUI.inventory = player.GetComponent<PlayerInventory>();
            progressionUI.skillTree = player.GetComponent<PlayerSkillTree>();
            progressionUI.weaponController = player.GetComponent<PlayerWeaponController>();
            TutorialPopupSystem popupSystem = ui.AddComponent<TutorialPopupSystem>();
            popupSystem.openingTitle = "The Drowned Bell";
            popupSystem.openingBody = "You are the nameless retainer of Kaigan Hollow. The clan drowned its bell to seal a storm heir, but Kurotsume has dragged the vow back from the water. Break his posture, reverse his lightning, and decide whether the valley remembers its dead.";

            foreach (var actor in scene.GetRootGameObjects())
                foreach (var model in actor.GetComponentsInChildren<Animator>(true))
                    if (model.name.EndsWith("_Model3D")) HeroAppearanceBuilder.Prepare(model);

            PrefabUtility.SaveAsPrefabAsset(player, Root + "/Prefabs/Player/PlayerPrototype.prefab");
            PrefabUtility.SaveAsPrefabAsset(baseEnemy, Root + "/Prefabs/Enemies/BaseEnemyPrototype.prefab");
            PrefabUtility.SaveAsPrefabAsset(bossEnemy, Root + "/Prefabs/Enemies/BossEnemyPrototype.prefab");

            var combat = new GameObject("CombatSystems").AddComponent<CombatSceneController>();
            combat.inventory = player.GetComponent<PlayerInventory>();
            combat.gameplayCamera = cameraObject.GetComponent<UnityEngine.Camera>();
            combat.combatHudRoot = ui;
            combat.arenaBoss = GameObject.Find("Boss_IronGateDaigo").GetComponent<BossEnemyAI>();
            StrategyExpansionBuilder.AddCombatEffects(combat.gameObject);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) return;

            // Strategy assets and scene objects are generated after their source combat prefabs exist.
            // Only the freshly generated scene is trimmed, after the combat copy has been saved.
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root == player || root == cameraObject || root == ui || root.GetComponent<DayNightCycle>() != null) continue;
                UnityEngine.Object.DestroyImmediate(root);
            }
            StrategyExpansionBuilder.BuildIntoScene(player);

            EditorSceneManager.SaveScene(scene, StrategyScenePath);
            EnsureSceneInBuildSettings(StrategyScenePath);
            EnsureSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Combat prototype scene built at {ScenePath}; strategy campaign scene built at {StrategyScenePath}");
        }

        static void EnsureSceneInBuildSettings(string scenePath)
        {
            EditorBuildSettingsScene[] currentScenes = EditorBuildSettings.scenes;
            if (currentScenes.Any(scene => string.Equals(scene.path, scenePath, System.StringComparison.OrdinalIgnoreCase)))
            {
                EditorBuildSettings.scenes = currentScenes.Select(scene =>
                {
                    if (string.Equals(scene.path, scenePath, System.StringComparison.OrdinalIgnoreCase))
                    {
                        scene.enabled = true;
                    }

                    return scene;
                }).ToArray();
                return;
            }

            EditorBuildSettings.scenes = currentScenes.Concat(new[] { new EditorBuildSettingsScene(scenePath, true) }).ToArray();
        }

        static void EnsureFolders()
        {
            // EnsureFolders creates every folder used by generated scripts, prefabs, materials, animations, and scenes.
            string[] folders =
            {
                Root + "/Scripts/Player",
                Root + "/Scripts/Combat",
                Root + "/Scripts/AI",
                Root + "/Scripts/Camera",
                Root + "/Scripts/Core",
                Root + "/Scripts/Environment",
                Root + "/Scripts/UI",
                Root + "/Scripts/NPC",
                Root + "/Scripts/Inventory",
                Root + "/Scripts/Skills",
                Root + "/Scripts/Weapons",
                Root + "/Scripts/Editor",
                Root + "/Prefabs/Player",
                Root + "/Prefabs/Enemies",
                Root + "/Prefabs/Combat",
                Root + "/Scenes",
                Root + "/ScriptableObjects",
                Root + "/Materials",
                Root + "/Animations"
            };

            foreach (string folder in folders)
            {
                Directory.CreateDirectory(folder);
            }
        }

        static Material CreateMaterial(string name, Color color)
        {
            // name becomes the .mat filename, and color is assigned every build so tuning updates existing materials.
            // CreateMaterial reuses existing project materials so repeated scene builds do not duplicate assets.
            string path = Root + "/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                // URP is preferred, Standard is the fallback for projects without URP shader support.
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = color;
            return material;
        }

        static Material CreateCharacterMaterial(string name, Color color)
        {
            Material material = CreateMaterial(name, color);
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(HeroAlbedoPath);
            if (albedo != null)
            {
                material.mainTexture = albedo;
                if (material.HasProperty("_BaseMap"))
                {
                    material.SetTexture("_BaseMap", albedo);
                }
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        static Material CreateTransparentMaterial(string name, Color color)
        {
            // name/color are passed to CreateMaterial, then blend settings make the result render as transparent water.
            // CreateTransparentMaterial makes readable water surfaces while staying inside Unity built-in shader options.
            Material material = CreateMaterial(name, color);
            material.color = color;
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = 3000;
            return material;
        }

        static RuntimeAnimatorController CreateSingleSwordController()
        {
            // CreateSingleSwordController maps player/base-enemy state names to local SingleSword FBX clips.
            // The player and base enemies use the SingleSword clips already present in the Hero pack.
            return CreateAnimatorController(
                Root + "/Animations/SingleSwordPrototype.controller",
                new AnimationSet
                {
                    idle = "Assets/Model3D/Heroes/Animation/SingleSword/Idle_Battle_SingleSword.fbx",
                    move = "Assets/Model3D/Heroes/Animation/SingleSword/InPlace/MoveFWD_Battle_InPlace_SingleSword.fbx",
                    sprint = "Assets/Model3D/Heroes/Animation/SingleSword/InPlace/SprintFWD_Battle_InPlace_SingleSword.fbx",
                    block = "Assets/Model3D/Heroes/Animation/SingleSword/Defend_SingleSword.fbx",
                    deflect = "Assets/Model3D/Heroes/Animation/SingleSword/Defendhit_SingleSword.fbx",
                    parry = "Assets/Model3D/Heroes/Animation/SingleSword/Defendhit_SingleSword.fbx",
                    hit = "Assets/Model3D/Heroes/Animation/SingleSword/GetHit01_SingleSword.fbx",
                    stagger = "Assets/Model3D/Heroes/Animation/SingleSword/Dizzy_SingleSword.fbx",
                    death = "Assets/Model3D/Heroes/Animation/SingleSword/Die01_SingleSword.fbx",
                    attack1 = "Assets/Model3D/Heroes/Animation/SingleSword/InPlace/Combo01_InPlace_SingleSword.fbx",
                    attack2 = "Assets/Model3D/Heroes/Animation/SingleSword/InPlace/Combo02_InPlace_SingleSword.fbx",
                    attack3 = "Assets/Model3D/Heroes/Animation/SingleSword/InPlace/Combo03_InPlace_SingleSword.fbx",
                    attack4 = "Assets/Model3D/Heroes/Animation/SingleSword/InPlace/Combo04_InPlace_SingleSword.fbx",
                    attack5 = "Assets/Model3D/Heroes/Animation/SingleSword/InPlace/Combo05_InPlace_SingleSword.fbx",
                    deathblowAttack = "Assets/Model3D/Heroes/Animation/SingleSword/Attack04_Start_SingleSword.fbx",
                    deathblowVictim = "Assets/Model3D/Heroes/Animation/SingleSword/Die02_SingleSword.fbx",
                    skillWhirlwind = "Assets/Model3D/Heroes/Animation/SingleSword/Attack04_Spinning_SingleSword.fbx",
                    skillIchimonji = "Assets/Model3D/Heroes/Animation/SingleSword/Attack04_SingleSword.fbx",
                    skillAshinaCross = "Assets/Model3D/Heroes/Animation/SingleSword/Attack04_Start_SingleSword.fbx",
                    skillHighMonk = "Assets/Model3D/Heroes/Animation/SingleSword/InPlace/JumpFullSpin_InPlace_SingleSword.fbx"
                });
        }

        static RuntimeAnimatorController CreateTwoHandSwordController()
        {
            // CreateTwoHandSwordController maps boss state names to local two-hand sword combo clips.
            // The boss uses heavier two-hand sword clips for slower windups and broader silhouettes.
            return CreateAnimatorController(
                Root + "/Animations/TwoHandSwordPrototype.controller",
                new AnimationSet
                {
                    idle = "Assets/Model3D/Heroes/Animation/TwoHandSword/Idle_Battle_THS.fbx",
                    move = "Assets/Model3D/Heroes/Animation/TwoHandSword/InPlace/MoveFWD_Battle_InPlace_THS.fbx",
                    sprint = "Assets/Model3D/Heroes/Animation/TwoHandSword/InPlace/SprintFWD_Battle_InPlace_THS.fbx",
                    block = "Assets/Model3D/Heroes/Animation/TwoHandSword/Defend_THS.fbx",
                    deflect = "Assets/Model3D/Heroes/Animation/TwoHandSword/DefendHit_THS.fbx",
                    parry = "Assets/Model3D/Heroes/Animation/TwoHandSword/DefendHit_THS.fbx",
                    hit = "Assets/Model3D/Heroes/Animation/TwoHandSword/GetHit01_THS.fbx",
                    stagger = "Assets/Model3D/Heroes/Animation/TwoHandSword/Dizzy_THS.fbx",
                    death = "Assets/Model3D/Heroes/Animation/TwoHandSword/Die01_THS.fbx",
                    attack1 = "Assets/Model3D/Heroes/Animation/TwoHandSword/InPlace/Combo01_InPlace_THS.fbx",
                    attack2 = "Assets/Model3D/Heroes/Animation/TwoHandSword/InPlace/Combo02_InPlace_THS.fbx",
                    attack3 = "Assets/Model3D/Heroes/Animation/TwoHandSword/InPlace/Combo03_InPlace_THS.fbx",
                    attack4 = "Assets/Model3D/Heroes/Animation/TwoHandSword/InPlace/Combo04_InPlace_THS.fbx",
                    attack5 = "Assets/Model3D/Heroes/Animation/TwoHandSword/InPlace/Combo05_InPlace_THS.fbx",
                    deathblowAttack = "Assets/Model3D/Heroes/Animation/TwoHandSword/Attack04_Start_THS.fbx",
                    deathblowVictim = "Assets/Model3D/Heroes/Animation/TwoHandSword/Die02_THS.fbx",
                    skillWhirlwind = "Assets/Model3D/Heroes/Animation/TwoHandSword/Attack04_Spining_THS.fbx",
                    skillIchimonji = "Assets/Model3D/Heroes/Animation/TwoHandSword/Attack04_THS.fbx",
                    skillAshinaCross = "Assets/Model3D/Heroes/Animation/TwoHandSword/Attack04_Start_THS.fbx",
                    skillHighMonk = "Assets/Model3D/Heroes/Animation/TwoHandSword/InPlace/JumpFullSpin_InPlace_THS.fbx"
                });
        }

        static RuntimeAnimatorController CreateSpearController()
        {
            // CreateSpearController maps spear movement, combat, deathblow, and skill states to local Spear clips.
            return CreateAnimatorController(
                Root + "/Animations/SpearPrototype.controller",
                new AnimationSet
                {
                    idle = "Assets/Model3D/Heroes/Animation/Spear/Idle_Battle_Spear.fbx",
                    move = "Assets/Model3D/Heroes/Animation/Spear/InPlace/MoveFWD_Battle_InPlace_Spear.fbx",
                    sprint = "Assets/Model3D/Heroes/Animation/Spear/InPlace/SprintFWD_Battle_InPlace_Spear.fbx",
                    block = "Assets/Model3D/Heroes/Animation/Spear/Defend_Spear.fbx",
                    deflect = "Assets/Model3D/Heroes/Animation/Spear/DefendHit_Spear.fbx",
                    parry = "Assets/Model3D/Heroes/Animation/Spear/DefendHit_Spear.fbx",
                    hit = "Assets/Model3D/Heroes/Animation/Spear/GetHit01_Spear.fbx",
                    stagger = "Assets/Model3D/Heroes/Animation/Spear/Dizzy_Spear.fbx",
                    death = "Assets/Model3D/Heroes/Animation/Spear/Die01_Spear.fbx",
                    attack1 = "Assets/Model3D/Heroes/Animation/Spear/InPlace/Combo01_InPlace_Spear.fbx",
                    attack2 = "Assets/Model3D/Heroes/Animation/Spear/InPlace/Combo02_InPlace_Spear.fbx",
                    attack3 = "Assets/Model3D/Heroes/Animation/Spear/InPlace/Combo03_InPlace_Spear.fbx",
                    attack4 = "Assets/Model3D/Heroes/Animation/Spear/InPlace/Combo04_InPlace_Spear.fbx",
                    attack5 = "Assets/Model3D/Heroes/Animation/Spear/InPlace/Combo05_InPlace_Spear.fbx",
                    deathblowAttack = "Assets/Model3D/Heroes/Animation/Spear/Attack04_Start_Spear.fbx",
                    deathblowVictim = "Assets/Model3D/Heroes/Animation/Spear/Die02_Spear.fbx",
                    skillWhirlwind = "Assets/Model3D/Heroes/Animation/Spear/Attack04_Spear.fbx",
                    skillIchimonji = "Assets/Model3D/Heroes/Animation/Spear/Attack04_Maintain_Spear.fbx",
                    skillAshinaCross = "Assets/Model3D/Heroes/Animation/Spear/Attack04_Start_Spear.fbx",
                    skillHighMonk = "Assets/Model3D/Heroes/Animation/Spear/InPlace/JumpFullSpin_InPlace_Spear.fbx"
                });
        }

        static RuntimeAnimatorController CreateDoubleSwordController()
        {
            // CreateDoubleSwordController maps dual-blade movement, combat, deathblow, and skill states to local DoubleSword clips.
            return CreateAnimatorController(
                Root + "/Animations/DoubleSwordPrototype.controller",
                new AnimationSet
                {
                    idle = "Assets/Model3D/Heroes/Animation/DoubleSword/Idle_Battle_DoubleSword.fbx",
                    move = "Assets/Model3D/Heroes/Animation/DoubleSword/InPlace/MoveFWD_Battle_InPlace_DoubleSword.fbx",
                    sprint = "Assets/Model3D/Heroes/Animation/DoubleSword/InPlace/SprintFWD_Battle_InPlace_DoubleSword.fbx",
                    block = "Assets/Model3D/Heroes/Animation/DoubleSword/Defend_DoubleSword.fbx",
                    deflect = "Assets/Model3D/Heroes/Animation/DoubleSword/DefendHit_DoubleSword.fbx",
                    parry = "Assets/Model3D/Heroes/Animation/DoubleSword/DefendHit_DoubleSword.fbx",
                    hit = "Assets/Model3D/Heroes/Animation/DoubleSword/GetHit01_DoubleSword.fbx",
                    stagger = "Assets/Model3D/Heroes/Animation/DoubleSword/Dizzy_DoubleSword.fbx",
                    death = "Assets/Model3D/Heroes/Animation/DoubleSword/Die01_DoubleSword.fbx",
                    attack1 = "Assets/Model3D/Heroes/Animation/DoubleSword/InPlace/Combo01_InPlace_DoubleSword.fbx",
                    attack2 = "Assets/Model3D/Heroes/Animation/DoubleSword/InPlace/Combo02_InPlace_DoubleSword.fbx",
                    attack3 = "Assets/Model3D/Heroes/Animation/DoubleSword/InPlace/Combo03_InPlace_DoubleSword.fbx",
                    attack4 = "Assets/Model3D/Heroes/Animation/DoubleSword/InPlace/Combo04_InPlace_DoubleSword.fbx",
                    attack5 = "Assets/Model3D/Heroes/Animation/DoubleSword/InPlace/Combo05_InPlace_DoubleSword.fbx",
                    deathblowAttack = "Assets/Model3D/Heroes/Animation/DoubleSword/Attack04_Start_DoubleSword.fbx",
                    deathblowVictim = "Assets/Model3D/Heroes/Animation/DoubleSword/Die02_DoubleSword.fbx",
                    skillWhirlwind = "Assets/Model3D/Heroes/Animation/DoubleSword/Attack04_Spinning_DoubleSword.fbx",
                    skillIchimonji = "Assets/Model3D/Heroes/Animation/DoubleSword/Attack04_DoubleSword.fbx",
                    skillAshinaCross = "Assets/Model3D/Heroes/Animation/DoubleSword/Attack04_Start_DoubleSword.fbx",
                    skillHighMonk = "Assets/Model3D/Heroes/Animation/DoubleSword/InPlace/JumpFullSpin_InPlace_DoubleSword.fbx"
                });
        }

        static RuntimeAnimatorController CreateBowController()
        {
            // CreateBowController maps bow movement and ranged attack states to local BowAndArrow clips.
            return CreateAnimatorController(
                Root + "/Animations/BowPrototype.controller",
                new AnimationSet
                {
                    idle = "Assets/Model3D/Heroes/Animation/BowAndArrow/Idle_Battle_BowAndArrow.fbx",
                    move = "Assets/Model3D/Heroes/Animation/BowAndArrow/InPlace/MoveFWD_Battle_InPlace_BowAndArrow.fbx",
                    sprint = "Assets/Model3D/Heroes/Animation/BowAndArrow/InPlace/SprintFWD_Battle_InPlace_BowAndArrow.fbx",
                    block = "Assets/Model3D/Heroes/Animation/BowAndArrow/Defend_BowAndArrow.fbx",
                    deflect = "Assets/Model3D/Heroes/Animation/BowAndArrow/DefendHit_BowAndArrow.fbx",
                    parry = "Assets/Model3D/Heroes/Animation/BowAndArrow/DefendHit_BowAndArrow.fbx",
                    hit = "Assets/Model3D/Heroes/Animation/BowAndArrow/GetHit01_BowAndArrow.fbx",
                    stagger = "Assets/Model3D/Heroes/Animation/BowAndArrow/Dizzy_BowAndArrow.fbx",
                    death = "Assets/Model3D/Heroes/Animation/BowAndArrow/Die01_BowAndArrow.fbx",
                    attack1 = "Assets/Model3D/Heroes/Animation/BowAndArrow/InPlace/Combo01_InPlace_BowAndArrow.fbx",
                    attack2 = "Assets/Model3D/Heroes/Animation/BowAndArrow/InPlace/Combo02_InPlace_BowAndArrow.fbx",
                    attack3 = "Assets/Model3D/Heroes/Animation/BowAndArrow/InPlace/Combo03_InPlace_BowAndArrow.fbx",
                    attack4 = "Assets/Model3D/Heroes/Animation/BowAndArrow/InPlace/Combo04_InPlace_BowAndArrow.fbx",
                    attack5 = "Assets/Model3D/Heroes/Animation/BowAndArrow/InPlace/Combo05_InPlace_BowAndArrow.fbx",
                    deathblowAttack = "Assets/Model3D/Heroes/Animation/BowAndArrow/InPlace/Combo04_InPlace_BowAndArrow.fbx",
                    deathblowVictim = "Assets/Model3D/Heroes/Animation/BowAndArrow/Die02_BowAndArrow.fbx",
                    skillWhirlwind = "Assets/Model3D/Heroes/Animation/BowAndArrow/InPlace/JumpFullSpin_InPlace_BowAndArrow.fbx",
                    skillIchimonji = "Assets/Model3D/Heroes/Animation/BowAndArrow/InPlace/Combo05_InPlace_BowAndArrow.fbx",
                    skillAshinaCross = "Assets/Model3D/Heroes/Animation/BowAndArrow/InPlace/Combo03_InPlace_BowAndArrow.fbx",
                    skillHighMonk = "Assets/Model3D/Heroes/Animation/BowAndArrow/InPlace/JumpFullSpin_InPlace_BowAndArrow.fbx"
                });
        }

        static RuntimeAnimatorController CreateMagicWandController()
        {
            // CreateMagicWandController maps caster movement and spell attack states to local MagicWand clips.
            return CreateAnimatorController(
                Root + "/Animations/MagicWandPrototype.controller",
                new AnimationSet
                {
                    idle = "Assets/Model3D/Heroes/Animation/MagicWand/Idle_Battle_MagicWand.fbx",
                    move = "Assets/Model3D/Heroes/Animation/MagicWand/InPlace/MoveFWD_Battle_InPlace_MagicWand.fbx",
                    sprint = "Assets/Model3D/Heroes/Animation/MagicWand/InPlace/SprintFWD_Battle_InPlace_MagicWand.fbx",
                    block = "Assets/Model3D/Heroes/Animation/MagicWand/Defend_MagicWand.fbx",
                    deflect = "Assets/Model3D/Heroes/Animation/MagicWand/DefendHit_MagicWand.fbx",
                    parry = "Assets/Model3D/Heroes/Animation/MagicWand/DefendHit_MagicWand.fbx",
                    hit = "Assets/Model3D/Heroes/Animation/MagicWand/GetHit01_MagicWand.fbx",
                    stagger = "Assets/Model3D/Heroes/Animation/MagicWand/Dizzy_MagicWand.fbx",
                    death = "Assets/Model3D/Heroes/Animation/MagicWand/Die01_MagicWand.fbx",
                    attack1 = "Assets/Model3D/Heroes/Animation/MagicWand/InPlace/Combo01_InPlace_MagicWand.fbx",
                    attack2 = "Assets/Model3D/Heroes/Animation/MagicWand/InPlace/Combo02_InPlace_MagicWand.fbx",
                    attack3 = "Assets/Model3D/Heroes/Animation/MagicWand/InPlace/Combo03_InPlace_MagicWand.fbx",
                    attack4 = "Assets/Model3D/Heroes/Animation/MagicWand/InPlace/Combo04_InPlace_MagicWand.fbx",
                    attack5 = "Assets/Model3D/Heroes/Animation/MagicWand/InPlace/Combo05_InPlace_MagicWand.fbx",
                    deathblowAttack = "Assets/Model3D/Heroes/Animation/MagicWand/Attack04_Start_MagicWand.fbx",
                    deathblowVictim = "Assets/Model3D/Heroes/Animation/MagicWand/Die02_MagicWand.fbx",
                    skillWhirlwind = "Assets/Model3D/Heroes/Animation/MagicWand/Attack04_Spinning_MagicWand.fbx",
                    skillIchimonji = "Assets/Model3D/Heroes/Animation/MagicWand/Attack04_MagicWand.fbx",
                    skillAshinaCross = "Assets/Model3D/Heroes/Animation/MagicWand/Attack04_Start_MagicWand.fbx",
                    skillHighMonk = "Assets/Model3D/Heroes/Animation/MagicWand/InPlace/JumpFullSpin_InPlace_MagicWand.fbx"
                });
        }

        static RuntimeAnimatorController CreateSwordAndShieldController()
        {
            // CreateSwordAndShieldController maps shield boss states to local SwordAndShield clips.
            return CreateAnimatorController(
                Root + "/Animations/SwordAndShieldPrototype.controller",
                new AnimationSet
                {
                    idle = "Assets/Model3D/Heroes/Animation/SwordAndShield/Idle_Battle_SwordAndShiled.fbx",
                    move = "Assets/Model3D/Heroes/Animation/SwordAndShield/InPlace/MoveFWD_Battle_InPlace_SwordAndShield.fbx",
                    sprint = "Assets/Model3D/Heroes/Animation/SwordAndShield/InPlace/SprintFWD_Battle_InPlace_SwordAndShield.fbx",
                    block = "Assets/Model3D/Heroes/Animation/SwordAndShield/Defend_SwordAndShield.fbx",
                    deflect = "Assets/Model3D/Heroes/Animation/SwordAndShield/DefendHit_SwordAndShield.fbx",
                    parry = "Assets/Model3D/Heroes/Animation/SwordAndShield/DefendHit_SwordAndShield.fbx",
                    hit = "Assets/Model3D/Heroes/Animation/SwordAndShield/GetHit01_SwordAndShield.fbx",
                    stagger = "Assets/Model3D/Heroes/Animation/SwordAndShield/Dizzy_SwordAndShield.fbx",
                    death = "Assets/Model3D/Heroes/Animation/SwordAndShield/Die01_SwordAndShield.fbx",
                    attack1 = "Assets/Model3D/Heroes/Animation/SwordAndShield/InPlace/Combo01_InPlace_SwordAndShield.fbx",
                    attack2 = "Assets/Model3D/Heroes/Animation/SwordAndShield/InPlace/Combo02_InPlace_SwordAndShield.fbx",
                    attack3 = "Assets/Model3D/Heroes/Animation/SwordAndShield/InPlace/Combo03_InPlace_SwordAndShield.fbx",
                    attack4 = "Assets/Model3D/Heroes/Animation/SwordAndShield/InPlace/Combo04_InPlace_SwordAndShield.fbx",
                    attack5 = "Assets/Model3D/Heroes/Animation/SwordAndShield/InPlace/Combo05_InPlace_SwordAndShield.fbx",
                    deathblowAttack = "Assets/Model3D/Heroes/Animation/SwordAndShield/Attack04_Start_SwordAndShield.fbx",
                    deathblowVictim = "Assets/Model3D/Heroes/Animation/SwordAndShield/Die02_SwordAndShield.fbx",
                    skillWhirlwind = "Assets/Model3D/Heroes/Animation/SwordAndShield/Attack04_Spinning_SwordAndShield.fbx",
                    skillIchimonji = "Assets/Model3D/Heroes/Animation/SwordAndShield/Attack04_SwordAndShiled.fbx",
                    skillAshinaCross = "Assets/Model3D/Heroes/Animation/SwordAndShield/Attack04_Start_SwordAndShield.fbx",
                    skillHighMonk = "Assets/Model3D/Heroes/Animation/SwordAndShield/InPlace/JumpFull_Spin_InPlace_SwordAndShield.fbx"
                });
        }

        static RuntimeAnimatorController CreateNoWeaponController()
        {
            // CreateNoWeaponController maps NPC state names to no-weapon clips so story characters can idle safely.
            // NPCs use no-weapon clips because they are non-combat story characters.
            return CreateAnimatorController(
                Root + "/Animations/NoWeaponNpcPrototype.controller",
                new AnimationSet
                {
                    idle = "Assets/Model3D/Heroes/Animation/NoWeapon/Idle_Normal_NoWeapon.fbx",
                    move = "Assets/Model3D/Heroes/Animation/NoWeapon/MoveFWD_Normal_InPlace_NoWeapon.fbx",
                    sprint = "Assets/Model3D/Heroes/Animation/NoWeapon/MoveFWD_Battle_InPlace_NoWeapon.fbx",
                    block = "Assets/Model3D/Heroes/Animation/NoWeapon/Defend_NoWeapon.fbx",
                    deflect = "Assets/Model3D/Heroes/Animation/NoWeapon/DefendHit_NoWeapon.fbx",
                    parry = "Assets/Model3D/Heroes/Animation/NoWeapon/DefendHit_NoWeapon.fbx",
                    hit = "Assets/Model3D/Heroes/Animation/NoWeapon/GetHit01_NoWeapon.fbx",
                    stagger = "Assets/Model3D/Heroes/Animation/NoWeapon/Dizzy_NoWeapon.fbx",
                    death = "Assets/Model3D/Heroes/Animation/NoWeapon/Die01_NoWeapon.fbx",
                    attack1 = "Assets/Model3D/Heroes/Animation/NoWeapon/Attack01_NoWeapon.fbx",
                    attack2 = "Assets/Model3D/Heroes/Animation/NoWeapon/Attack02_NoWeapon.fbx",
                    attack3 = "Assets/Model3D/Heroes/Animation/NoWeapon/Attack03_NoWeapon.fbx",
                    attack4 = "Assets/Model3D/Heroes/Animation/NoWeapon/Attack04_NoWeapon.fbx",
                    attack5 = "Assets/Model3D/Heroes/Animation/NoWeapon/Attack05_NoWeapon.fbx",
                    deathblowAttack = "Assets/Model3D/Heroes/Animation/NoWeapon/Attack04_Start_NoWeapon.fbx",
                    deathblowVictim = "Assets/Model3D/Heroes/Animation/NoWeapon/Die02_NoWeapon.fbx",
                    skillWhirlwind = "Assets/Model3D/Heroes/Animation/NoWeapon/Attack04_Spinning_NoWeapon.fbx",
                    skillIchimonji = "Assets/Model3D/Heroes/Animation/NoWeapon/Attack04_NoWeapon.fbx",
                    skillAshinaCross = "Assets/Model3D/Heroes/Animation/NoWeapon/Attack04_Start_NoWeapon.fbx",
                    skillHighMonk = "Assets/Model3D/Heroes/Animation/NoWeapon/Attack05_NoWeapon.fbx"
                });
        }

        static AnimatorController CreateAnimatorController(string controllerPath, AnimationSet clips)
        {
            // controllerPath is overwritten, and clips provides the FBX paths for each named Animator state.
            // The generated controller uses direct state names that CharacterAnimatorBridge can crossfade to by string.
            AssetDatabase.DeleteAsset(controllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

            CreateState(stateMachine, "Idle", LoadClip(clips.idle), new Vector3(260f, 40f, 0f), true);
            CreateState(stateMachine, "Move", LoadClip(clips.move), new Vector3(260f, 100f, 0f), false);
            CreateState(stateMachine, "Sprint", LoadClip(clips.sprint), new Vector3(260f, 160f, 0f), false);
            CreateState(stateMachine, "Block", LoadClip(clips.block), new Vector3(260f, 220f, 0f), false);
            CreateState(stateMachine, "Deflect", LoadClip(clips.deflect), new Vector3(260f, 280f, 0f), false);
            CreateState(stateMachine, "Parry", LoadClip(clips.parry), new Vector3(260f, 340f, 0f), false);
            CreateState(stateMachine, "Hit", LoadClip(clips.hit), new Vector3(560f, 20f, 0f), false);
            CreateState(stateMachine, "Stagger", LoadClip(clips.stagger), new Vector3(560f, 80f, 0f), false);
            CreateState(stateMachine, "Death", LoadClip(clips.death), new Vector3(560f, 140f, 0f), false);
            CreateState(stateMachine, "Attack1", LoadClip(clips.attack1), new Vector3(560f, 220f, 0f), false);
            CreateState(stateMachine, "Attack2", LoadClip(clips.attack2), new Vector3(560f, 280f, 0f), false);
            CreateState(stateMachine, "Attack3", LoadClip(clips.attack3), new Vector3(560f, 340f, 0f), false);
            CreateState(stateMachine, "Attack4", LoadClip(clips.attack4), new Vector3(560f, 400f, 0f), false);
            CreateState(stateMachine, "Attack5", LoadClip(clips.attack5), new Vector3(560f, 460f, 0f), false);
            CreateState(stateMachine, "DeathblowAttack", LoadClip(clips.deathblowAttack), new Vector3(860f, 160f, 0f), false);
            CreateState(stateMachine, "DeathblowVictim", LoadClip(clips.deathblowVictim), new Vector3(860f, 220f, 0f), false);
            CreateState(stateMachine, "die_deathblow", LoadClip(clips.deathblowVictim), new Vector3(860f, 250f, 0f), false);
            CreateState(stateMachine, "SkillWhirlwind", LoadClip(clips.skillWhirlwind), new Vector3(860f, 300f, 0f), false);
            CreateState(stateMachine, "SkillIchimonjiDouble", LoadClip(clips.skillIchimonji), new Vector3(860f, 360f, 0f), false);
            CreateState(stateMachine, "SkillAshinaCross", LoadClip(clips.skillAshinaCross), new Vector3(860f, 420f, 0f), false);
            CreateState(stateMachine, "SkillHighMonk", LoadClip(clips.skillHighMonk), new Vector3(860f, 480f, 0f), false);
            DuelMotionBuilder.AddMotions(controller, Path.GetFileNameWithoutExtension(controllerPath).Replace("Prototype", ""));

            return controller;
        }

        static void CreateState(AnimatorStateMachine stateMachine, string name, Motion motion, Vector3 position, bool isDefault)
        {
            // stateMachine receives the state, name must match CharacterAnimatorBridge, position is editor graph layout.
            // CreateState adds a single animation clip state without transitions because scripts control crossfades.
            AnimatorState state = stateMachine.AddState(name, position);
            state.motion = motion;
            state.speed = 1f;

            if (isDefault)
            {
                stateMachine.defaultState = state;
            }
        }

        static AnimationClip LoadClip(string path)
        {
            // path is an FBX asset path; the returned AnimationClip is the first real clip, not Unity's preview clip.
            // FBX animation assets contain preview clips, so the first non-preview clip is the one used at runtime.
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(asset => !asset.name.StartsWith("__preview__"));
            if (clip == null)
            {
                Debug.LogWarning($"Animation clip not found at {path}");
            }

            return clip;
        }

        static void CreateLargeMap(Material stoneMaterial, Material woodMaterial, Material waterMaterial, Material grassMaterial, Material autumnMaterial, Material shrineMaterial, Material roofMaterial, Material indoorFloorMaterial, Material goldMaterial)
        {
            // The material parameters style the primitive blockout by surface type: stone, wood, and water.
            // CreateLargeMap blocks out a larger traversal space with training, village, water, bridge, and boss areas.
            CreateObstacle("Area2_Foundation", new Vector3(0f, -0.5f, 86f), new Vector3(82f, 1f, 64f), stoneMaterial);
            CreateObstacle("Area3_Foundation", new Vector3(96f, -0.5f, 86f), new Vector3(62f, 1f, 58f), grassMaterial);
            CreateObstacle("Area2_Underground_Floor", new Vector3(0f, -18.5f, 88f), new Vector3(58f, 1f, 54f), indoorFloorMaterial);
            CreateObstacle("Area2_Underground_Wall_North", new Vector3(0f, -14.5f, 116f), new Vector3(60f, 8f, 2f), stoneMaterial);
            CreateObstacle("Area2_Underground_Wall_West", new Vector3(-30f, -14.5f, 88f), new Vector3(2f, 8f, 56f), stoneMaterial);
            CreateObstacle("Area2_Underground_Wall_East", new Vector3(30f, -14.5f, 88f), new Vector3(2f, 8f, 56f), stoneMaterial);
            CreateObstacle("Area2_Underground_Altar", new Vector3(0f, -16.8f, 108f), new Vector3(10f, 2.4f, 3f), goldMaterial);

            CreateObstacle("TrainingYard_Ring", new Vector3(0f, 0.08f, 6f), new Vector3(18f, 0.18f, 18f), stoneMaterial);
            CreateObstacle("Shrine_Platform", new Vector3(-18f, 0.45f, -8f), new Vector3(18f, 0.9f, 14f), stoneMaterial);
            CreateObstacle("Village_Path", new Vector3(-20f, 0.05f, 13f), new Vector3(14f, 0.15f, 28f), stoneMaterial);
            CreateObstacle("East_Gate_Platform", new Vector3(22f, 0.45f, 12f), new Vector3(14f, 0.9f, 22f), stoneMaterial);
            CreateObstacle("Boss_Courtyard", new Vector3(8f, 0.75f, 40f), new Vector3(28f, 1.5f, 20f), stoneMaterial);
            CreateObstacle("Broken_Bridge", new Vector3(0f, 1.05f, 25f), new Vector3(7f, 0.35f, 18f), woodMaterial);
            CreateObstacle("Bridge_Gap_Left", new Vector3(-6.5f, 1f, 25f), new Vector3(2f, 0.4f, 9f), woodMaterial);
            CreateObstacle("Bridge_Gap_Right", new Vector3(6.5f, 1f, 25f), new Vector3(2f, 0.4f, 9f), woodMaterial);

            CreateObstacle("North_CliffWall", new Vector3(0f, 4.5f, 66f), new Vector3(92f, 9f, 3f), stoneMaterial);
            CreateObstacle("West_CliffWall", new Vector3(-46f, 4.5f, 18f), new Vector3(3f, 9f, 98f), stoneMaterial);
            CreateObstacle("East_CliffWall", new Vector3(46f, 4.5f, 18f), new Vector3(3f, 9f, 98f), stoneMaterial);
            CreateObstacle("South_Ridge", new Vector3(0f, 2.2f, -31f), new Vector3(92f, 4.4f, 3f), stoneMaterial);

            CreateObstacle("Watchtower_Base", new Vector3(-24f, 2f, 28f), new Vector3(5f, 4f, 5f), woodMaterial);
            CreateObstacle("Watchtower_Top", new Vector3(-24f, 5.2f, 28f), new Vector3(8f, 0.6f, 8f), woodMaterial);
            CreateObstacle("Gate_LeftPillar", new Vector3(18f, 3f, 22f), new Vector3(3f, 6f, 3f), stoneMaterial);
            CreateObstacle("Gate_RightPillar", new Vector3(28f, 3f, 22f), new Vector3(3f, 6f, 3f), stoneMaterial);
            CreateObstacle("Gate_Beam", new Vector3(23f, 6.5f, 22f), new Vector3(13f, 2f, 2.5f), stoneMaterial);
            CreateObstacle("Boss_Altar", new Vector3(8f, 2.1f, 47f), new Vector3(10f, 2.8f, 4f), stoneMaterial);
            CreateObstacle("Village_Stall_A", new Vector3(-25f, 1f, 8f), new Vector3(5f, 2f, 3f), woodMaterial);
            CreateObstacle("Village_Stall_B", new Vector3(-15f, 1f, 19f), new Vector3(5f, 2f, 3f), woodMaterial);
            CreateObstacle("Training_Block_A", new Vector3(-5f, 0.8f, 2f), new Vector3(2f, 1.6f, 5f), stoneMaterial);
            CreateObstacle("Training_Block_B", new Vector3(6f, 0.8f, -3f), new Vector3(4f, 1.6f, 2f), stoneMaterial);
            CreateObstacle("Shrine_Roof", new Vector3(-18f, 3.4f, -14f), new Vector3(15f, 0.5f, 8f), woodMaterial);
            CreateObstacle("Shrine_Stair_01", new Vector3(-18f, 1.05f, -18f), new Vector3(10f, 0.35f, 3f), stoneMaterial);
            CreateObstacle("Shrine_Stair_02", new Vector3(-18f, 1.65f, -21f), new Vector3(8f, 0.35f, 3f), stoneMaterial);
            CreateObstacle("OuterWall_Ramp", new Vector3(35f, 2.6f, 30f), new Vector3(6f, 0.45f, 18f), stoneMaterial);
            CreateObstacle("OuterWall_Walkway", new Vector3(35f, 5.2f, 40f), new Vector3(8f, 0.55f, 22f), stoneMaterial);
            CreateObstacle("HiddenDojo_Floor", new Vector3(32f, 0.3f, -12f), new Vector3(16f, 0.6f, 14f), woodMaterial);
            CreateObstacle("HiddenDojo_LeftWall", new Vector3(23.5f, 2.1f, -12f), new Vector3(1f, 4.2f, 14f), woodMaterial);
            CreateObstacle("HiddenDojo_RightWall", new Vector3(40.5f, 2.1f, -12f), new Vector3(1f, 4.2f, 14f), woodMaterial);
            CreateObstacle("HiddenDojo_BackWall", new Vector3(32f, 2.1f, -19.5f), new Vector3(17f, 4.2f, 1f), woodMaterial);

            CreateObstacle("Canal_WestBank", new Vector3(-35f, 0.15f, 27f), new Vector3(3f, 0.3f, 30f), stoneMaterial);
            CreateObstacle("Canal_EastBank", new Vector3(-17f, 0.15f, 27f), new Vector3(3f, 0.3f, 30f), stoneMaterial);
            CreateObstacle("Cistern_SteppingStone_A", new Vector3(-26f, 0.3f, 18f), new Vector3(2.6f, 0.6f, 2.6f), stoneMaterial);
            CreateObstacle("Cistern_SteppingStone_B", new Vector3(-26f, 0.3f, 30f), new Vector3(2.6f, 0.6f, 2.6f), stoneMaterial);
            CreateObstacle("Cistern_Island", new Vector3(-34f, 0.55f, 39f), new Vector3(8f, 1.1f, 8f), stoneMaterial);
            CreateObstacle("Cistern_BrokenPier", new Vector3(-28f, 0.9f, 43f), new Vector3(12f, 0.35f, 2.4f), woodMaterial);
            CreateObstacle("MoonPool_Island", new Vector3(22f, 0.45f, 43f), new Vector3(3.2f, 0.9f, 3.2f), stoneMaterial);
            CreateWaterVolume("Sunken_Canal_Water", new Vector3(-26f, -0.45f, 27f), new Vector3(16f, 2.1f, 28f), waterMaterial, 1.15f);
            CreateWaterVolume("Sunken_Canal_DeepWater", new Vector3(-33f, -0.65f, 41f), new Vector3(18f, 2.6f, 16f), waterMaterial, 1.3f);
            CreateWaterVolume("BossCourtyard_MoonPool", new Vector3(18f, -0.45f, 42f), new Vector3(10f, 2.1f, 8f), waterMaterial, 1.15f);

            CreateObstacle("Outer_MossField_West", new Vector3(-62f, 0.05f, 10f), new Vector3(28f, 0.12f, 58f), grassMaterial);
            CreateObstacle("Outer_MossField_East", new Vector3(58f, 0.05f, -14f), new Vector3(32f, 0.12f, 54f), grassMaterial);
            CreateObstacle("Autumn_Grove_Floor", new Vector3(34f, 0.06f, -18f), new Vector3(28f, 0.12f, 26f), autumnMaterial);
            CreateObstacle("Granary_Floor", new Vector3(54f, 0.2f, -48f), new Vector3(26f, 0.4f, 22f), woodMaterial);
            CreateObstacle("Granary_NorthWall", new Vector3(54f, 2.2f, -59.5f), new Vector3(26f, 4.4f, 1f), woodMaterial);
            CreateObstacle("Granary_EastWall", new Vector3(67.5f, 2.2f, -48f), new Vector3(1f, 4.4f, 22f), woodMaterial);
            CreateObstacle("Granary_WestWall", new Vector3(40.5f, 2.2f, -48f), new Vector3(1f, 4.4f, 22f), woodMaterial);
            CreateObstacle("Granary_Roof", new Vector3(54f, 4.8f, -48f), new Vector3(28f, 0.55f, 24f), roofMaterial);

            CreateObstacle("BellMonastery_Court", new Vector3(-58f, 0.18f, -44f), new Vector3(32f, 0.35f, 26f), stoneMaterial);
            CreateObstacle("BellMonastery_Bell", new Vector3(-58f, 3.4f, -55f), new Vector3(5f, 6.8f, 5f), goldMaterial);
            CreateObstacle("BellMonastery_PillarA", new Vector3(-70f, 2.5f, -34f), new Vector3(2f, 5f, 2f), shrineMaterial);
            CreateObstacle("BellMonastery_PillarB", new Vector3(-46f, 2.5f, -34f), new Vector3(2f, 5f, 2f), shrineMaterial);
            CreateObstacle("ArcherCliff_Platform", new Vector3(-62f, 5.2f, 18f), new Vector3(18f, 0.75f, 18f), stoneMaterial);
            CreateObstacle("ArcherCliff_Ramp", new Vector3(-52f, 2.4f, 18f), new Vector3(8f, 0.45f, 28f), stoneMaterial);
            CreateObstacle("ArcherCliff_BackWall", new Vector3(-72f, 8f, 18f), new Vector3(2f, 8f, 22f), stoneMaterial);

            CreateIndoorHall(stoneMaterial, woodMaterial, shrineMaterial, roofMaterial, indoorFloorMaterial, goldMaterial);
        }

        static void CreateIndoorHall(Material stoneMaterial, Material woodMaterial, Material shrineMaterial, Material roofMaterial, Material indoorFloorMaterial, Material goldMaterial)
        {
            // CreateIndoorHall creates an interior archive area inside the larger outdoor map.
            CreateObstacle("ArchiveHall_Floor", new Vector3(-10f, 0.2f, 90f), new Vector3(34f, 0.4f, 30f), indoorFloorMaterial);
            CreateObstacle("ArchiveHall_BackWall", new Vector3(-10f, 3.2f, 105f), new Vector3(34f, 6.4f, 1.2f), stoneMaterial);
            CreateObstacle("ArchiveHall_LeftWall", new Vector3(-27f, 3.2f, 90f), new Vector3(1.2f, 6.4f, 30f), stoneMaterial);
            CreateObstacle("ArchiveHall_RightWall", new Vector3(7f, 3.2f, 90f), new Vector3(1.2f, 6.4f, 30f), stoneMaterial);
            CreateObstacle("ArchiveHall_Roof", new Vector3(-10f, 6.6f, 90f), new Vector3(36f, 0.8f, 32f), roofMaterial);
            CreateObstacle("ArchiveHall_EntryLintel", new Vector3(-10f, 4.6f, 75f), new Vector3(20f, 3f, 1.2f), shrineMaterial);
            CreateObstacle("ArchiveHall_LeftDoorFrame", new Vector3(-21f, 2.5f, 75f), new Vector3(2f, 5f, 1.2f), shrineMaterial);
            CreateObstacle("ArchiveHall_RightDoorFrame", new Vector3(1f, 2.5f, 75f), new Vector3(2f, 5f, 1.2f), shrineMaterial);
            CreateObstacle("Archive_Bookcase_A", new Vector3(-21f, 1.8f, 92f), new Vector3(1.4f, 3.6f, 10f), woodMaterial);
            CreateObstacle("Archive_Bookcase_B", new Vector3(1f, 1.8f, 92f), new Vector3(1.4f, 3.6f, 10f), woodMaterial);
            CreateObstacle("Archive_Altar", new Vector3(-10f, 1f, 101f), new Vector3(8f, 2f, 2.5f), goldMaterial);
        }

        static void CreateAbyssLayout(Material abyssMaterial)
        {
            // CreateAbyssLayout places lethal trigger volumes in the gaps between the three major areas.
            CreateAbyssKillVolume("Abyss_Area1_Area2_Chasm", new Vector3(0f, -8f, 50f), new Vector3(92f, 16f, 28f), abyssMaterial);
            CreateAbyssKillVolume("Abyss_Area2_Area3_Chasm", new Vector3(52f, -8f, 86f), new Vector3(30f, 16f, 68f), abyssMaterial);
            CreateAbyssKillVolume("Abyss_WestOverflow", new Vector3(-76f, -8f, 20f), new Vector3(22f, 16f, 160f), abyssMaterial);
            CreateAbyssKillVolume("Abyss_EastOverflow", new Vector3(132f, -8f, 60f), new Vector3(22f, 16f, 160f), abyssMaterial);
            CreateAbyssKillVolume("Abyss_GlobalLowPlane", new Vector3(20f, -30f, 40f), new Vector3(220f, 8f, 220f), abyssMaterial);
        }

        static void CreateTutorialTriggers()
        {
            // CreateTutorialTriggers places invisible teaching volumes at the first encounter with each mechanic.
            // Tutorial triggers deliver focused lessons when the player reaches each mechanic for the first time.
            CreateTutorialTrigger(
                "Tutorial_ParryDeflect",
                new Vector3(0f, 1.1f, -2f),
                new Vector3(8f, 2.2f, 5f),
                "Steel Answers Steel",
                "Tap K/RMB at impact to parry. If the timing is late, you still get a shorter deflect window. Holding block is safer but builds posture.",
                "tutorial_parry");

            CreateTutorialTrigger(
                "Tutorial_Grapple",
                new Vector3(1f, 2.2f, 10f),
                new Vector3(10f, 4.4f, 7f),
                "Hook Before Fear",
                "Look toward a cyan grapple point and press E. The hook always pulls toward the nearest valid point in front of the camera.",
                "tutorial_grapple");

            CreateTutorialTrigger(
                "Tutorial_Water",
                new Vector3(-26f, 1.1f, 18f),
                new Vector3(18f, 2.2f, 10f),
                "The Sunken Road",
                "Water changes movement into swimming. Use WASD to swim, Space to rise, and K/RMB to dive.",
                "tutorial_water");

            CreateTutorialTrigger(
                "Tutorial_Lightning",
                new Vector3(7f, 1.2f, 31f),
                new Vector3(18f, 2.4f, 8f),
                "Lightning Reversal",
                "Kurotsume's lightning bypasses normal guard. Jump before it lands, then press attack while airborne to reverse the strike.",
                "tutorial_lightning");

            CreateTutorialTrigger(
                "Tutorial_ProgressionMenus",
                new Vector3(-6f, 1.1f, -8f),
                new Vector3(8f, 2.2f, 6f),
                "Memory and Steel",
                "Press I to open inventory and T to open the skill tree. Unlock combat arts, equip one, then press R to use it.",
                "tutorial_progression_menus");
        }

        static void CreateItemPickups(Material consumableMaterial, Material weaponMaterial)
        {
            // CreateItemPickups places prototype inventory, skill point, and weapon pickups around the training route.
            CreateItemPickup("Pickup_HealingGourd", new Vector3(-3f, 0.7f, -4f), consumableMaterial, PlayerInventory.CreateConsumable("healing_gourd", "Healing Gourd", "Restores vitality during combat.", 3, 45f, 0f), 1);
            CreateItemPickup("Pickup_Pellet", new Vector3(4f, 0.7f, -4f), consumableMaterial, PlayerInventory.CreateConsumable("pellet", "Pellet", "Reduces posture pressure.", 5, 0f, 35f), 2);
            CreateItemPickup("Pickup_SkillScroll", new Vector3(-14f, 1.1f, -8f), consumableMaterial, PlayerInventory.CreateSkillPoint("esoteric_text_fragment", "Esoteric Text Fragment", 3), 1);
            CreateItemPickup("Pickup_DoctrineScroll", new Vector3(31f, 1f, -12f), consumableMaterial, PlayerInventory.CreateSkillPoint("ashina_doctrine_fragment", "Ashina Doctrine Fragment", 2), 1);
            CreateItemPickup("Pickup_MibuWater", new Vector3(-34f, 1.3f, 39f), consumableMaterial, PlayerInventory.CreateConsumable("mibu_water", "Mibu Water", "Restores vitality and relieves posture pressure.", 2, 30f, 45f), 1);
            CreateItemPickup("Pickup_Odachi", new Vector3(17f, 1.1f, 10f), weaponMaterial, PlayerInventory.CreateWeaponItem("weapon_odachi", "Temple Odachi", "odachi"), 1);
            CreateItemPickup("Pickup_Spear", new Vector3(-25f, 1.1f, 22f), weaponMaterial, PlayerInventory.CreateWeaponItem("weapon_spear", "Loaded Spear", "spear"), 1);
            CreateItemPickup("Pickup_DualBlades", new Vector3(23f, 1.1f, 18f), weaponMaterial, PlayerInventory.CreateWeaponItem("weapon_dual_blades", "Twin Fang Blades", "dual_blades"), 1);
        }

        static void CreateItemPickup(string name, Vector3 position, Material material, ItemDefinition item, int quantity)
        {
            // name/position place the pickup, item/quantity configure what the inventory receives.
            GameObject pickup = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pickup.name = name;
            pickup.transform.position = position;
            pickup.transform.localScale = new Vector3(0.65f, 0.65f, 0.65f);
            ApplyMaterial(pickup, material);

            Collider collider = pickup.GetComponent<Collider>();
            collider.isTrigger = true;

            ItemPickup itemPickup = pickup.AddComponent<ItemPickup>();
            itemPickup.item = item;
            itemPickup.quantity = quantity;
        }

        static GameObject CreateNpc(string speakerName, Vector3 position, RuntimeAnimatorController animatorController, string bodyName, string cloakName, string[] lines, string storyRole)
        {
            // speakerName/storyRole/lines define dialogue, position places the NPC, and bodyName/cloakName choose visible meshes.
            // CreateNpc builds a non-combat character with a modular model and dialogue data.
            GameObject npc = new GameObject("NPC_" + speakerName.Replace(" ", string.Empty));
            npc.transform.position = position;
            npc.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            GameObject visual = CreateCharacterModel(speakerName + "_Model3D", npc.transform, animatorController, Vector3.one * 0.9f, bodyName, cloakName);
            CreateHeadAttachment(speakerName + "_HeadModel", NpcHeadPath, visual.transform);
            CreateHeadAttachment(speakerName + "_HairModel", NpcHairPath, visual.transform);

            NpcDialogue dialogue = npc.AddComponent<NpcDialogue>();
            dialogue.speakerName = speakerName;
            dialogue.storyRole = storyRole;
            dialogue.lines = lines;
            dialogue.interactionRadius = 3.4f;
            dialogue.lookAtPoint = CreateLockPoint(npc.transform, 1.55f);
            return npc;
        }

        static GameObject CreatePlayer(Material bodyMaterial, Material hitboxMaterial, RuntimeAnimatorController animatorController)
        {
            // bodyMaterial tints visuals, hitboxMaterial is for hidden debug primitives, animatorController drives the model.
            // CreatePlayer assembles movement, combat, lock-on, grapple, interaction, and special counter components.
            GameObject player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0f, -6f);
            TrySetTag(player, "Player");

            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);

            HealthComponent health = player.AddComponent<HealthComponent>();
            health.maxHealth = 120f;

            PostureComponent posture = player.AddComponent<PostureComponent>();
            posture.maxPosture = 100f;
            posture.recoveryRate = 6f;
            posture.recoveryDelay = 5f;

            Combatant combatant = player.AddComponent<Combatant>();
            combatant.team = Team.Player;
            combatant.deathOnPostureBreak = false;
            combatant.defendedPushbackChance = 0.5f;

            PlayerInputHandler input = player.AddComponent<PlayerInputHandler>();
            LockOnController lockOn = player.AddComponent<LockOnController>();
            PlayerMovement movement = player.AddComponent<PlayerMovement>();
            GrapplingHookController grapple = player.AddComponent<GrapplingHookController>();
            player.AddComponent<PlayerInteraction>();
            PlayerCombat combat = player.AddComponent<PlayerCombat>();
            player.AddComponent<PlayerSpecialDefense>();
            player.AddComponent<PlayerPierceCounter>();
            player.AddComponent<PlayerInventory>();
            player.AddComponent<PlayerSkillTree>();
            player.AddComponent<PlayerWeaponController>();
            CharacterAnimatorBridge animatorBridge = player.AddComponent<CharacterAnimatorBridge>();

            movement.lockOn = lockOn;

            GameObject visual = CreateCharacterModel("Player_Model3D", player.transform, animatorController, Vector3.one * 0.95f, "Body03", "Cloak01");
            TintModel(visual, bodyMaterial);
            CreateHeadAttachment("Player_HeadModel", PlayerHeadPath, visual.transform);
            CreateHeadAttachment("Player_HairModel", PlayerHairPath, visual.transform);
            animatorBridge.animator = visual.GetComponentInChildren<Animator>();

            Hitbox hitbox = CreateHitbox("Player_AttackHitbox", player.transform, new Vector3(0f, 1.1f, 1.25f), 0.55f, hitboxMaterial);
            hitbox.owner = combatant;
            combat.meleeHitbox = hitbox;

            Hurtbox hurtbox = player.AddComponent<Hurtbox>();
            hurtbox.owner = combatant;

            lockOn.targetMask = ~0;
            grapple.grappleMask = ~0;

            return player;
        }

        static void ConfigurePlayerWeapons(GameObject player, RuntimeAnimatorController singleSwordController, RuntimeAnimatorController twoHandSwordController, RuntimeAnimatorController spearController, RuntimeAnimatorController doubleSwordController)
        {
            // ConfigurePlayerWeapons creates swappable weapon profiles that reuse model and animation assets already in the project.
            PlayerWeaponController weaponController = player.GetComponent<PlayerWeaponController>();
            weaponController.startingWeaponId = "katana";
            weaponController.weapons.Clear();
            weaponController.weapons.Add(CreateWeaponProfile("katana", "Ashina Katana", WeaponCategory.Sword, OneHandSwordPath, singleSwordController, Vector3.zero, Vector3.zero, Vector3.one));
            weaponController.weapons.Add(CreateWeaponProfile("odachi", "Temple Odachi", WeaponCategory.TwoHandSword, TwoHandSwordPath, twoHandSwordController, Vector3.zero, Vector3.zero, Vector3.one));
            weaponController.weapons.Add(CreateWeaponProfile("spear", "Loaded Spear", WeaponCategory.Spear, "Assets/Model3D/Heroes/Mesh/Weapons/Spear03.fbx", spearController, Vector3.zero, Vector3.zero, Vector3.one));
            weaponController.weapons.Add(CreateWeaponProfile("dual_blades", "Twin Fang Blades", WeaponCategory.DoubleSword, "Assets/Model3D/Heroes/Mesh/Weapons/OHS15_Sword.fbx", doubleSwordController, Vector3.zero, Vector3.zero, Vector3.one));
        }

        static WeaponProfile CreateWeaponProfile(string weaponId, string displayName, WeaponCategory category, string modelPath, RuntimeAnimatorController controller, Vector3 localPosition, Vector3 localEuler, Vector3 localScale)
        {
            // modelPath is loaded from project assets and controller is the matching animation set for that weapon family.
            return new WeaponProfile
            {
                weaponId = weaponId,
                displayName = displayName,
                category = category,
                weaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath),
                animatorController = controller,
                localPosition = localPosition,
                localEuler = localEuler,
                localScale = localScale,
                healthDamageMultiplier = category == WeaponCategory.TwoHandSword ? 1.25f : category == WeaponCategory.Spear ? 1.05f : 1f,
                postureDamageMultiplier = category == WeaponCategory.TwoHandSword ? 1.35f : category == WeaponCategory.Spear ? 1.2f : 1f,
                attackSpeedMultiplier = category == WeaponCategory.TwoHandSword ? 0.85f : category == WeaponCategory.DoubleSword ? 1.18f : 1f
            };
        }

        static GameObject CreateEnemy(string name, Vector3 position, Material bodyMaterial, Material hitboxMaterial, RuntimeAnimatorController animatorController)
        {
            // name/position identify the enemy in scene, materials style body and hitbox, controller supplies attack clips.
            GameObject enemy = new GameObject(name);
            enemy.transform.position = position;

            CharacterController controller = enemy.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.4f;
            controller.center = new Vector3(0f, 0.9f, 0f);

            HealthComponent health = enemy.AddComponent<HealthComponent>();
            health.maxHealth = 80f;

            PostureComponent posture = enemy.AddComponent<PostureComponent>();
            posture.maxPosture = 70f;
            posture.recoveryRate = 4f;
            posture.recoveryDelay = 6f;

            Combatant combatant = enemy.AddComponent<Combatant>();
            combatant.team = Team.Enemy;
            combatant.deathOnPostureBreak = true;
            combatant.defendedPushbackChance = 0.5f;

            Targetable targetable = enemy.AddComponent<Targetable>();
            targetable.combatant = combatant;
            targetable.lockPoint = CreateLockPoint(enemy.transform);

            Hurtbox hurtbox = enemy.AddComponent<Hurtbox>();
            hurtbox.owner = combatant;

            CharacterAnimatorBridge animatorBridge = enemy.AddComponent<CharacterAnimatorBridge>();
            BaseEnemyAI ai = enemy.AddComponent<BaseEnemyAI>();
            Hitbox hitbox = CreateHitbox(name + "_AttackHitbox", enemy.transform, new Vector3(0f, 1.05f, 1.15f), 0.55f, hitboxMaterial);
            hitbox.owner = combatant;
            ai.meleeHitbox = hitbox;

            GameObject visual = CreateCharacterModel(name + "_Model3D", enemy.transform, animatorController, Vector3.one * 0.9f, "Body09", "Cloak02");
            TintModel(visual, bodyMaterial);
            CreateHeadAttachment(name + "_HeadModel", EnemyHeadPath, visual.transform);
            CreateHeadAttachment(name + "_HeadGearModel", EnemyHairPath, visual.transform);
            CreateWeaponModel(name + "_SwordModel", OneHandSwordPath, visual.transform, enemy.transform, new Vector3(0.48f, 1.05f, 0.55f), new Vector3(8f, 0f, 0f), Vector3.one * 0.9f);
            animatorBridge.animator = visual.GetComponentInChildren<Animator>();

            return enemy;
        }

        static BossEnemyAI[] CreateAdditionalBosses(Material hitboxMaterial, RuntimeAnimatorController spearController, RuntimeAnimatorController doubleSwordController, RuntimeAnimatorController bowController, RuntimeAnimatorController wandController, RuntimeAnimatorController shieldController, RuntimeAnimatorController singleSwordController, RuntimeAnimatorController twoHandSwordController, Material tealMaterial, Material violetMaterial, Material goldMaterial, Material autumnMaterial, Material shrineMaterial, Material bossMaterial)
        {
            // CreateAdditionalBosses places seven optional bosses that showcase different weapon families and attack rules.
            return new[]
            {
                CreateVariantBoss(
                    "Boss_SpearSaintRen",
                    "Ren, Spear Saint of the Reed Gate",
                    new Vector3(-18f, 0f, 84f),
                    tealMaterial,
                    hitboxMaterial,
                    spearController,
                    SpearPath,
                    null,
                    "Body07",
                    "Cloak02",
                    1.12f,
                    190f,
                    118f,
                    3.25f,
                    new[]
                    {
                        new BossEnemyAI.AttackPattern { name = "Reed Thrust", range = 4.6f, windupTime = 0.22f, activeTime = 0.12f, recoveryTime = 0.34f, healthDamage = 14f, postureDamage = 28f, cooldown = 0.95f, minPhase = 1, animationIndex = 0, isPierce = true },
                        new BossEnemyAI.AttackPattern { name = "Three-Step Spear", range = 4.9f, windupTime = 0.24f, activeTime = 0.1f, recoveryTime = 0.45f, healthDamage = 10f, postureDamage = 18f, cooldown = 1.3f, minPhase = 1, comboHits = 3, comboInterval = 0.11f, animationIndex = 1, isPierce = true },
                        new BossEnemyAI.AttackPattern { name = "Hooking Sweep", range = 4.2f, windupTime = 0.42f, activeTime = 0.2f, recoveryTime = 0.7f, healthDamage = 22f, postureDamage = 42f, cooldown = 1.7f, minPhase = 2, animationIndex = 4, warningText = "SPEAR SWEEP: jump or deflect late." },
                        new BossEnemyAI.AttackPattern { name = "Reed-Gate Judgment", range = 5.2f, windupTime = 0.18f, activeTime = 0.09f, recoveryTime = 0.5f, healthDamage = 9f, postureDamage = 18f, cooldown = 1.4f, minPhase = 3, comboHits = 5, comboInterval = 0.08f, animationIndex = 0, isPierce = true }
                    }),
                CreateVariantBoss(
                    "Boss_TwinFangAya",
                    "Aya, Twin Fang Blade",
                    new Vector3(84f, 0f, 78f),
                    autumnMaterial,
                    hitboxMaterial,
                    doubleSwordController,
                    DualSwordPath,
                    OneHandSwordPath,
                    "Body11",
                    "Cloak01",
                    1.02f,
                    170f,
                    105f,
                    3.85f,
                    new[]
                    {
                        new BossEnemyAI.AttackPattern { name = "Fang Opener", range = 3.1f, windupTime = 0.16f, activeTime = 0.08f, recoveryTime = 0.28f, healthDamage = 9f, postureDamage = 15f, cooldown = 0.75f, minPhase = 1, comboHits = 2, comboInterval = 0.08f, animationIndex = 0 },
                        new BossEnemyAI.AttackPattern { name = "Crossed Claws", range = 3.2f, windupTime = 0.22f, activeTime = 0.09f, recoveryTime = 0.38f, healthDamage = 8f, postureDamage = 14f, cooldown = 1.15f, minPhase = 1, comboHits = 4, comboInterval = 0.07f, animationIndex = 1 },
                        new BossEnemyAI.AttackPattern { name = "Falling Fang", range = 3.6f, windupTime = 0.34f, activeTime = 0.16f, recoveryTime = 0.58f, healthDamage = 24f, postureDamage = 34f, cooldown = 1.7f, minPhase = 2, animationIndex = 4 },
                        new BossEnemyAI.AttackPattern { name = "Seven Fang Rush", range = 3.7f, windupTime = 0.14f, activeTime = 0.07f, recoveryTime = 0.55f, healthDamage = 7f, postureDamage = 13f, cooldown = 1.6f, minPhase = 3, comboHits = 7, comboInterval = 0.055f, animationIndex = 0 }
                    }),
                CreateVariantBoss(
                    "Boss_CraneArcherMina",
                    "Mina, White Crane Archer",
                    new Vector3(18f, 0f, 94f),
                    goldMaterial,
                    hitboxMaterial,
                    bowController,
                    BowPath,
                    null,
                    "Body14",
                    "Cloak03",
                    1.05f,
                    150f,
                    96f,
                    3.1f,
                    new[]
                    {
                        new BossEnemyAI.AttackPattern { name = "Piercing Arrow", range = 22f, windupTime = 0.46f, activeTime = 0.08f, recoveryTime = 0.45f, healthDamage = 18f, postureDamage = 24f, cooldown = 1.25f, canBeParried = true, minPhase = 1, animationIndex = 0, isRangedStrike = true, warningText = "ARROW: deflect the yellow line or close distance." },
                        new BossEnemyAI.AttackPattern { name = "Crane Talon", range = 3.1f, windupTime = 0.18f, activeTime = 0.1f, recoveryTime = 0.32f, healthDamage = 10f, postureDamage = 18f, cooldown = 0.85f, minPhase = 1, comboHits = 2, comboInterval = 0.08f, animationIndex = 1 },
                        new BossEnemyAI.AttackPattern { name = "Fan Volley", range = 24f, windupTime = 0.32f, activeTime = 0.05f, recoveryTime = 0.52f, healthDamage = 8f, postureDamage = 14f, cooldown = 1.8f, canBeParried = true, minPhase = 2, comboHits = 3, comboInterval = 0.09f, animationIndex = 2, isRangedStrike = true, warningText = "VOLLEY: keep rhythm and deflect." },
                        new BossEnemyAI.AttackPattern { name = "Sky-Severing Shot", range = 26f, windupTime = 0.72f, activeTime = 0.08f, recoveryTime = 0.7f, healthDamage = 34f, postureDamage = 46f, cooldown = 2.6f, canBeParried = true, minPhase = 3, animationIndex = 4, isRangedStrike = true, warningText = "HEAVY ARROW: perfect deflect or break line of sight." }
                    }),
                CreateVariantBoss(
                    "Boss_OnmyojiSora",
                    "Sora, Violet Onmyoji",
                    new Vector3(0f, -17.8f, 76f),
                    violetMaterial,
                    hitboxMaterial,
                    wandController,
                    WandPath,
                    null,
                    "Body18",
                    "Cloak03",
                    1.1f,
                    165f,
                    110f,
                    2.85f,
                    new[]
                    {
                        new BossEnemyAI.AttackPattern { name = "Charm Bolt", range = 18f, windupTime = 0.4f, activeTime = 0.08f, recoveryTime = 0.48f, healthDamage = 20f, postureDamage = 18f, cooldown = 1.3f, canBeParried = false, minPhase = 1, animationIndex = 0, isRangedStrike = true, warningText = "MAGIC BOLT: dodge; guard will not stop it." },
                        new BossEnemyAI.AttackPattern { name = "Wand Spiral", range = 3.3f, windupTime = 0.22f, activeTime = 0.12f, recoveryTime = 0.44f, healthDamage = 10f, postureDamage = 16f, cooldown = 1.0f, minPhase = 1, comboHits = 3, comboInterval = 0.1f, animationIndex = 1 },
                        new BossEnemyAI.AttackPattern { name = "Spirit Snare", range = 19f, windupTime = 0.64f, activeTime = 0.08f, recoveryTime = 0.65f, healthDamage = 26f, postureDamage = 50f, cooldown = 2.2f, canBeParried = false, minPhase = 2, animationIndex = 3, isRangedStrike = true, warningText = "SNARE: sprint sideways before it completes." },
                        new BossEnemyAI.AttackPattern { name = "Moon Hex", range = 20f, windupTime = 0.72f, activeTime = 0.08f, recoveryTime = 0.7f, healthDamage = 34f, postureDamage = 58f, cooldown = 2.8f, canBeParried = false, minPhase = 3, animationIndex = 4, isRangedStrike = true, warningText = "MOON HEX: dodge, then punish recovery." }
                    }),
                CreateVariantBoss(
                    "Boss_IronGateDaigo",
                    "Daigo, Iron Gate Captain",
                    new Vector3(108f, 0f, 94f),
                    shrineMaterial,
                    hitboxMaterial,
                    shieldController,
                    OneHandSwordPath,
                    ShieldPath,
                    "Body06",
                    "Cloak02",
                    1.18f,
                    210f,
                    150f,
                    2.65f,
                    new[]
                    {
                        new BossEnemyAI.AttackPattern { name = "Shield Check", range = 3.1f, windupTime = 0.28f, activeTime = 0.16f, recoveryTime = 0.42f, healthDamage = 14f, postureDamage = 34f, cooldown = 1.0f, minPhase = 1, animationIndex = 0 },
                        new BossEnemyAI.AttackPattern { name = "Captain's Riposte", range = 3.2f, windupTime = 0.2f, activeTime = 0.1f, recoveryTime = 0.45f, healthDamage = 12f, postureDamage = 20f, cooldown = 1.25f, minPhase = 1, comboHits = 3, comboInterval = 0.12f, animationIndex = 1 },
                        new BossEnemyAI.AttackPattern { name = "Gate Crusher", range = 3.6f, windupTime = 0.58f, activeTime = 0.22f, recoveryTime = 0.8f, healthDamage = 30f, postureDamage = 60f, cooldown = 2.1f, minPhase = 2, animationIndex = 4, warningText = "GATE CRUSHER: heavy posture damage." },
                        new BossEnemyAI.AttackPattern { name = "Iron Wall Chain", range = 3.4f, windupTime = 0.24f, activeTime = 0.09f, recoveryTime = 0.6f, healthDamage = 9f, postureDamage = 21f, cooldown = 1.5f, minPhase = 3, comboHits = 5, comboInterval = 0.08f, animationIndex = 0 }
                    }),
                CreateVariantBoss(
                    "Boss_AxeButcherGoro",
                    "Goro, Axe Butcher of the Granary",
                    new Vector3(18f, 0f, -18f),
                    bossMaterial,
                    hitboxMaterial,
                    singleSwordController,
                    AxePath,
                    null,
                    "Body16",
                    "Cloak01",
                    1.2f,
                    220f,
                    135f,
                    2.55f,
                    new[]
                    {
                        new BossEnemyAI.AttackPattern { name = "Butcher Chop", range = 3.3f, windupTime = 0.46f, activeTime = 0.18f, recoveryTime = 0.58f, healthDamage = 24f, postureDamage = 42f, cooldown = 1.35f, minPhase = 1, animationIndex = 0 },
                        new BossEnemyAI.AttackPattern { name = "Meat Hook", range = 3.1f, windupTime = 0.24f, activeTime = 0.12f, recoveryTime = 0.42f, healthDamage = 14f, postureDamage = 24f, cooldown = 1.0f, minPhase = 1, comboHits = 2, comboInterval = 0.12f, animationIndex = 1 },
                        new BossEnemyAI.AttackPattern { name = "Granary Splitter", range = 3.8f, windupTime = 0.72f, activeTime = 0.24f, recoveryTime = 0.9f, healthDamage = 38f, postureDamage = 70f, cooldown = 2.3f, minPhase = 2, animationIndex = 4, warningText = "AXE OVERHEAD: deflect or move behind him." },
                        new BossEnemyAI.AttackPattern { name = "Blood Tax", range = 3.5f, windupTime = 0.18f, activeTime = 0.1f, recoveryTime = 0.55f, healthDamage = 13f, postureDamage = 20f, cooldown = 1.4f, minPhase = 3, comboHits = 4, comboInterval = 0.09f, animationIndex = 0 }
                    }),
                CreateVariantBoss(
                    "Boss_HammerMonkJin",
                    "Jin, Bell-Hammer Monk",
                    new Vector3(-18f, 0f, -18f),
                    goldMaterial,
                    hitboxMaterial,
                    twoHandSwordController,
                    HammerPath,
                    null,
                    "Body10",
                    "Cloak03",
                    1.22f,
                    235f,
                    155f,
                    2.45f,
                    new[]
                    {
                        new BossEnemyAI.AttackPattern { name = "Bell Knell", range = 3.7f, windupTime = 0.55f, activeTime = 0.22f, recoveryTime = 0.65f, healthDamage = 26f, postureDamage = 50f, cooldown = 1.6f, minPhase = 1, animationIndex = 0 },
                        new BossEnemyAI.AttackPattern { name = "Prayer Pound", range = 3.5f, windupTime = 0.36f, activeTime = 0.16f, recoveryTime = 0.5f, healthDamage = 16f, postureDamage = 30f, cooldown = 1.2f, minPhase = 1, comboHits = 2, comboInterval = 0.14f, animationIndex = 1 },
                        new BossEnemyAI.AttackPattern { name = "Temple Quake", range = 14f, windupTime = 0.84f, activeTime = 0.08f, recoveryTime = 0.72f, healthDamage = 28f, postureDamage = 62f, cooldown = 2.5f, canBeParried = false, minPhase = 2, animationIndex = 4, isRangedStrike = true, warningText = "GROUND SHOCK: jump before the quake lands." },
                        new BossEnemyAI.AttackPattern { name = "Six Bells", range = 3.8f, windupTime = 0.25f, activeTime = 0.1f, recoveryTime = 0.72f, healthDamage = 11f, postureDamage = 24f, cooldown = 1.8f, minPhase = 3, comboHits = 6, comboInterval = 0.1f, animationIndex = 0 }
                    })
            };
        }

        static BossEnemyAI CreateVariantBoss(string name, string bossTitle, Vector3 position, Material bodyMaterial, Material hitboxMaterial, RuntimeAnimatorController animatorController, string primaryWeaponPath, string secondaryWeaponPath, string bodyName, string cloakName, float visualScale, float healthValue, float postureValue, float baseMoveSpeed, BossEnemyAI.AttackPattern[] patterns)
        {
            // CreateVariantBoss builds one extra boss with configurable weapon, animation controller, stats, and patterns.
            GameObject boss = new GameObject(name);
            boss.transform.position = position;

            CharacterController controller = boss.AddComponent<CharacterController>();
            controller.height = 2.35f * visualScale;
            controller.radius = 0.5f * visualScale;
            controller.center = new Vector3(0f, controller.height * 0.5f, 0f);

            HealthComponent health = boss.AddComponent<HealthComponent>();
            health.maxHealth = healthValue;

            PostureComponent posture = boss.AddComponent<PostureComponent>();
            posture.maxPosture = postureValue;
            posture.recoveryRate = 2.4f;
            posture.recoveryDelay = 7.5f;

            Combatant combatant = boss.AddComponent<Combatant>();
            combatant.team = Team.Enemy;
            combatant.deathOnPostureBreak = true;
            combatant.defaultStaggerDuration = 2f;
            combatant.defendedPushbackChance = 0.1f;
            combatant.defendedPushbackDistance = 0.72f;

            Targetable targetable = boss.AddComponent<Targetable>();
            targetable.combatant = combatant;
            targetable.lockPoint = CreateLockPoint(boss.transform, 2.05f * visualScale);

            Hurtbox hurtbox = boss.AddComponent<Hurtbox>();
            hurtbox.owner = combatant;

            CharacterAnimatorBridge animatorBridge = boss.AddComponent<CharacterAnimatorBridge>();
            BossEnemyAI ai = boss.AddComponent<BossEnemyAI>();
            ai.bossTitle = bossTitle;
            ai.patterns = patterns;
            ai.detectionRange = 28f;
            ai.moveSpeed = baseMoveSpeed;
            ai.phaseTwoMoveSpeed = baseMoveSpeed + 0.35f;
            ai.phaseThreeMoveSpeed = baseMoveSpeed + 0.65f;

            Hitbox hitbox = CreateHitbox(name + "_AttackHitbox", boss.transform, new Vector3(0f, 1.25f * visualScale, 1.45f * visualScale), 0.72f * visualScale, hitboxMaterial);
            hitbox.owner = combatant;
            ai.meleeHitbox = hitbox;

            GameObject visual = CreateCharacterModel(name + "_Model3D", boss.transform, animatorController, Vector3.one * visualScale, bodyName, cloakName);
            TintModel(visual, bodyMaterial);
            CreateHeadAttachment(name + "_HeadModel", BossHeadPath, visual.transform);
            CreateHeadAttachment(name + "_HeadArmorModel", BossHairPath, visual.transform);
            CreateEquipmentModel(name + "_PrimaryWeapon", primaryWeaponPath, visual.transform, boss.transform, "weapon_r", new Vector3(0.62f, 1.25f, 0.75f), new Vector3(10f, 0f, 0f), Vector3.one * visualScale);
            if (!string.IsNullOrEmpty(secondaryWeaponPath))
            {
                CreateEquipmentModel(name + "_SecondaryWeapon", secondaryWeaponPath, visual.transform, boss.transform, "weapon_l", new Vector3(-0.5f, 1.2f, 0.7f), new Vector3(0f, 0f, 0f), Vector3.one * visualScale);
            }

            animatorBridge.animator = visual.GetComponentInChildren<Animator>();
            animatorBridge.sprintSpeedThreshold = baseMoveSpeed + 0.7f;
            return ai;
        }

        static GameObject CreateBoss(string name, Vector3 position, Material bodyMaterial, Material hitboxMaterial, RuntimeAnimatorController animatorController)
        {
            // CreateBoss builds the larger combatant, phase-based AI, boss targetable point, and two-hand sword model.
            GameObject boss = new GameObject(name);
            boss.transform.position = position;

            CharacterController controller = boss.AddComponent<CharacterController>();
            controller.height = 2.6f;
            controller.radius = 0.55f;
            controller.center = new Vector3(0f, 1.3f, 0f);

            HealthComponent health = boss.AddComponent<HealthComponent>();
            health.maxHealth = 220f;

            PostureComponent posture = boss.AddComponent<PostureComponent>();
            posture.maxPosture = 140f;
            posture.recoveryRate = 2.5f;
            posture.recoveryDelay = 7f;

            Combatant combatant = boss.AddComponent<Combatant>();
            combatant.team = Team.Enemy;
            combatant.deathOnPostureBreak = true;
            combatant.defaultStaggerDuration = 2f;
            combatant.defendedPushbackChance = 0.1f;
            combatant.defendedPushbackDistance = 0.75f;

            Targetable targetable = boss.AddComponent<Targetable>();
            targetable.combatant = combatant;
            targetable.lockPoint = CreateLockPoint(boss.transform, 2.1f);

            Hurtbox hurtbox = boss.AddComponent<Hurtbox>();
            hurtbox.owner = combatant;

            CharacterAnimatorBridge animatorBridge = boss.AddComponent<CharacterAnimatorBridge>();
            BossEnemyAI ai = boss.AddComponent<BossEnemyAI>();
            ai.bossTitle = "Kurotsume, Heir of the Drowned Bell";
            ai.patterns = new[]
            {
                new BossEnemyAI.AttackPattern { name = "Single Slash", range = 3f, windupTime = 0.32f, activeTime = 0.18f, recoveryTime = 0.42f, healthDamage = 18f, postureDamage = 28f, staggerDuration = 0.85f, cooldown = 1.1f, canBeParried = true, minPhase = 1, animationIndex = 0 },
                new BossEnemyAI.AttackPattern { name = "Ashina Cross", range = 3.1f, windupTime = 0.24f, activeTime = 0.13f, recoveryTime = 0.42f, healthDamage = 13f, postureDamage = 20f, staggerDuration = 0.85f, cooldown = 1.35f, canBeParried = true, minPhase = 1, comboHits = 2, comboInterval = 0.11f, animationIndex = 0 },
                new BossEnemyAI.AttackPattern { name = "Bell Spiral", range = 3.25f, windupTime = 0.26f, activeTime = 0.12f, recoveryTime = 0.48f, healthDamage = 10f, postureDamage = 17f, staggerDuration = 0.8f, cooldown = 1.55f, canBeParried = true, minPhase = 1, comboHits = 3, comboInterval = 0.12f, animationIndex = 1 },
                new BossEnemyAI.AttackPattern { name = "Sweeping Storm", range = 3.45f, windupTime = 0.22f, activeTime = 0.12f, recoveryTime = 0.44f, healthDamage = 11f, postureDamage = 18f, staggerDuration = 0.75f, cooldown = 1.45f, canBeParried = true, minPhase = 2, comboHits = 4, comboInterval = 0.1f, animationIndex = 0 },
                new BossEnemyAI.AttackPattern { name = "Fivefold Bell Chain", range = 3.65f, windupTime = 0.28f, activeTime = 0.11f, recoveryTime = 0.58f, healthDamage = 9f, postureDamage = 16f, staggerDuration = 0.75f, cooldown = 1.8f, canBeParried = true, minPhase = 2, comboHits = 5, comboInterval = 0.095f, animationIndex = 0 },
                new BossEnemyAI.AttackPattern { name = "Bell Splitter", range = 3.9f, windupTime = 0.66f, activeTime = 0.24f, recoveryTime = 0.78f, healthDamage = 30f, postureDamage = 55f, staggerDuration = 1.15f, cooldown = 2.1f, canBeParried = true, minPhase = 2, animationIndex = 4 },
                new BossEnemyAI.AttackPattern { name = "Drowned Lightning", range = 18f, windupTime = 0.85f, activeTime = 0.1f, recoveryTime = 0.9f, healthDamage = 40f, postureDamage = 75f, staggerDuration = 1.25f, cooldown = 4.4f, canBeParried = false, minPhase = 2, animationIndex = 4, isLightningReversal = true, lightningCounterWindow = 1.35f, warningText = "LIGHTNING: jump, then attack before landing to reverse it." },
                new BossEnemyAI.AttackPattern { name = "Storm Burial", range = 18f, windupTime = 0.62f, activeTime = 0.1f, recoveryTime = 0.65f, healthDamage = 46f, postureDamage = 85f, staggerDuration = 1.35f, cooldown = 3.25f, canBeParried = false, minPhase = 3, animationIndex = 4, isLightningReversal = true, lightningCounterWindow = 1.15f, warningText = "PHASE 3 LIGHTNING: jump now, attack in the air." },
                new BossEnemyAI.AttackPattern { name = "Kurotsume Verdict", range = 3.85f, windupTime = 0.18f, activeTime = 0.1f, recoveryTime = 0.5f, healthDamage = 10f, postureDamage = 22f, staggerDuration = 0.8f, cooldown = 1.35f, canBeParried = true, minPhase = 3, comboHits = 5, comboInterval = 0.08f, animationIndex = 0 }
            };

            Hitbox hitbox = CreateHitbox(name + "_AttackHitbox", boss.transform, new Vector3(0f, 1.4f, 1.5f), 0.8f, hitboxMaterial);
            hitbox.owner = combatant;
            ai.meleeHitbox = hitbox;

            GameObject visual = CreateCharacterModel(name + "_Model3D", boss.transform, animatorController, Vector3.one * 1.25f, "Body16", "Cloak03");
            TintModel(visual, bodyMaterial);
            CreateHeadAttachment(name + "_HeadModel", BossHeadPath, visual.transform);
            CreateHeadAttachment(name + "_HeadArmorModel", BossHairPath, visual.transform);
            CreateWeaponModel(name + "_TwoHandSwordModel", TwoHandSwordPath, visual.transform, boss.transform, new Vector3(0.62f, 1.35f, 0.78f), new Vector3(12f, 0f, 0f), Vector3.one * 1.2f);
            animatorBridge.animator = visual.GetComponentInChildren<Animator>();
            animatorBridge.sprintSpeedThreshold = 4.2f;

            return boss;
        }

        static GameObject CreateCharacterModel(string name, Transform parent, RuntimeAnimatorController controller, Vector3 scale, string bodyName, string cloakName)
        {
            // name/parent place the model, controller drives animation, scale sizes it, bodyName/cloakName pick mesh variants.
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(HeroBodyPath);
            GameObject model = source != null ? (GameObject)PrefabUtility.InstantiatePrefab(source) : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            model.name = name;
            model.transform.SetParent(parent);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = scale;
            RemoveColliders(model);
            SelectBodyVariant(model, bodyName, cloakName);

            Animator animator = model.GetComponentInChildren<Animator>();
            if (animator == null)
            {
                animator = model.AddComponent<Animator>();
            }

            animator.runtimeAnimatorController = controller;
            animator.avatar = LoadHeroAvatar();
            animator.applyRootMotion = false;
            return model;
        }

        static Avatar LoadHeroAvatar()
        {
            // LoadHeroAvatar returns the shared humanoid Avatar used to retarget all Hero animation clips.
            // All character animation clips in the Hero pack copy their humanoid Avatar from this shared source.
            return AssetDatabase.LoadAllAssetsAtPath(HeroAvatarPath).OfType<Avatar>().FirstOrDefault();
        }

        static GameObject CreateHeadAttachment(string name, string assetPath, Transform animatedModelRoot)
        {
            // assetPath is a head/hair FBX, animatedModelRoot is searched for the humanoid head bone.
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            Transform headBone = FindDeepChild(animatedModelRoot, "head");
            if (source == null || headBone == null)
            {
                return null;
            }

            GameObject attachment = (GameObject)PrefabUtility.InstantiatePrefab(source);
            attachment.name = name;
            attachment.transform.SetParent(headBone);
            attachment.transform.localPosition = Vector3.zero;
            attachment.transform.localRotation = Quaternion.identity;
            attachment.transform.localScale = Vector3.one;
            RemoveColliders(attachment);
            return attachment;
        }

        static GameObject CreateWeaponModel(string name, string assetPath, Transform animatedModelRoot, Transform fallbackParent, Vector3 fallbackLocalPosition, Vector3 fallbackLocalEuler, Vector3 fallbackScale)
        {
            // The fallback parameters place the weapon near the character if the rig lacks a weapon_r bone.
            return CreateEquipmentModel(name, assetPath, animatedModelRoot, fallbackParent, "weapon_r", fallbackLocalPosition, fallbackLocalEuler, fallbackScale);
        }

        static GameObject CreateEquipmentModel(string name, string assetPath, Transform animatedModelRoot, Transform fallbackParent, string socketName, Vector3 fallbackLocalPosition, Vector3 fallbackLocalEuler, Vector3 fallbackScale)
        {
            // socketName selects the rig bone, while fallback values keep the item visible if that bone is missing.
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (source == null)
            {
                return null;
            }

            GameObject weapon = (GameObject)PrefabUtility.InstantiatePrefab(source);
            weapon.name = name;
            Transform weaponBone = FindDeepChild(animatedModelRoot, socketName);
            if (weaponBone != null)
            {
                weapon.transform.SetParent(weaponBone);
                weapon.transform.localPosition = Vector3.zero;
                weapon.transform.localRotation = Quaternion.identity;
                weapon.transform.localScale = Vector3.one;
            }
            else
            {
                weapon.transform.SetParent(fallbackParent);
                weapon.transform.localPosition = fallbackLocalPosition;
                weapon.transform.localRotation = Quaternion.Euler(fallbackLocalEuler);
                weapon.transform.localScale = fallbackScale;
            }

            RemoveColliders(weapon);
            return weapon;
        }

        static void SelectBodyVariant(GameObject model, string bodyName, string cloakName)
        {
            // bodyName and cloakName are the only Body*/Cloak* meshes kept active on the modular character FBX.
            foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool keepBody = renderer.name == bodyName;
                bool keepCloak = renderer.name == cloakName;
                bool isVariantMesh = renderer.name.StartsWith("Body") || renderer.name.StartsWith("Cloak");
                renderer.gameObject.SetActive(!isVariantMesh || keepBody || keepCloak);
            }
        }

        static Transform FindDeepChild(Transform root, string childName)
        {
            // root is searched recursively by exact childName and returns null if no transform matches.
            if (root.name == childName)
            {
                return root;
            }

            foreach (Transform child in root)
            {
                Transform match = FindDeepChild(child, childName);
                if (match != null)
                {
                    return match;
                }
            }

            return null;
        }

        static void RemoveColliders(GameObject root)
        {
            // root may contain imported mesh colliders; DestroyImmediate removes them during editor-time scene generation.
            foreach (Collider collider in root.GetComponentsInChildren<Collider>())
            {
                Object.DestroyImmediate(collider);
            }
        }

        static void TintModel(GameObject root, Material fallbackMaterial)
        {
            // fallbackMaterial is only assigned to renderers that do not already have a material from the asset.
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            foreach (Renderer renderer in renderers)
            {
                if (renderer.sharedMaterial == null)
                {
                    renderer.sharedMaterial = fallbackMaterial;
                }
            }
        }

        static Hitbox CreateHitbox(string name, Transform parent, Vector3 localPosition, float radius, Material material)
        {
            // name identifies the hitbox, parent attaches it to an actor, localPosition/radius define its attack volume.
            GameObject hitboxObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hitboxObject.name = name;
            hitboxObject.transform.SetParent(parent);
            hitboxObject.transform.localPosition = localPosition;
            hitboxObject.transform.localScale = Vector3.one * radius;
            HideRenderer(hitboxObject);

            Rigidbody body = hitboxObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            // A kinematic rigidbody lets trigger callbacks fire reliably without physics forces moving the hitbox.

            return hitboxObject.AddComponent<Hitbox>();
        }

        static Transform CreateLockPoint(Transform parent, float height = 1.45f)
        {
            // parent owns the point, and height raises it near the chest/head for camera lock-on framing.
            GameObject lockPoint = new GameObject("LockOnPoint");
            lockPoint.transform.SetParent(parent);
            lockPoint.transform.localPosition = new Vector3(0f, height, 0f);
            return lockPoint.transform;
        }

        static GameObject CreateCamera(GameObject player)
        {
            // player supplies the follow target, input source, and lock-on source for the ThirdPersonCamera.
            GameObject cameraObject = new GameObject("Main Camera");
            TrySetTag(cameraObject, "MainCamera");
            cameraObject.transform.position = new Vector3(0f, 4f, -11f);
            cameraObject.transform.rotation = Quaternion.Euler(18f, 0f, 0f);

            UnityEngine.Camera camera = cameraObject.AddComponent<UnityEngine.Camera>();
            camera.fieldOfView = 62f;
            camera.nearClipPlane = 0.05f;
            cameraObject.AddComponent<AudioListener>();

            ThirdPersonCamera follow = cameraObject.AddComponent<ThirdPersonCamera>();
            follow.target = player.transform;
            follow.input = player.GetComponent<PlayerInputHandler>();
            follow.lockOn = player.GetComponent<LockOnController>();
            return cameraObject;
        }

        static void CreateGrapplePoint(string name, Vector3 position, Material material)
        {
            // name/position place the hook marker, material colors it cyan for readability.
            // Grapple points are trigger spheres selected by camera-facing logic in GrapplingHookController.
            GameObject point = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            point.name = name;
            point.transform.position = position;
            point.transform.localScale = Vector3.one * 0.7f;
            ApplyMaterial(point, material);

            Collider collider = point.GetComponent<Collider>();
            collider.isTrigger = true;

            point.AddComponent<GrapplePoint>();
        }

        static void CreateObstacle(string name, Vector3 position, Vector3 scale, Material material)
        {
            // name/position/scale define the primitive blockout cube, material communicates its surface type.
            // Obstacles use primitive cubes to keep the blockout editable and dependency-free.
            GameObject obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obstacle.name = name;
            obstacle.transform.position = position;
            obstacle.transform.localScale = scale;
            ApplyMaterial(obstacle, material);
        }

        static void CreateWaterVolume(string name, Vector3 position, Vector3 scale, Material material, float surfaceOffset)
        {
            // surfaceOffset controls the swim surface height relative to the trigger cube center.
            // Water volumes are visible trigger cubes that switch PlayerMovement into swimming.
            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Cube);
            water.name = name;
            water.transform.position = position;
            water.transform.localScale = scale;
            ApplyMaterial(water, material);

            Collider collider = water.GetComponent<Collider>();
            collider.isTrigger = true;

            WaterVolume volume = water.AddComponent<WaterVolume>();
            volume.surfaceOffset = surfaceOffset;
        }

        static void CreateFastTravelNetwork(GameObject player, Material material)
        {
            // CreateFastTravelNetwork creates the central travel system and one idol per major region.
            GameObject systemObject = new GameObject("FastTravelSystem");
            FastTravelSystem system = systemObject.AddComponent<FastTravelSystem>();
            system.player = player.GetComponent<PlayerMovement>();

            system.points.Add(CreateFastTravelPoint("FastTravel_Area1_Shrine", "area_1_shrine", "Dilapidated Shrine", "Area 1: Ashen Outskirts", new Vector3(0f, 0.15f, -24f), true, material));
            system.points.Add(CreateFastTravelPoint("FastTravel_Area2_Gate", "area_2_gate", "Broken Reed Gate", "Area 2: Drowned Gate", new Vector3(0f, 0.15f, 72f), false, material));
            system.points.Add(CreateFastTravelPoint("FastTravel_Area3_Plateau", "area_3_plateau", "Storm Plateau", "Area 3: Upper Plateau", new Vector3(92f, 0.15f, 72f), false, material));
            system.points.Add(CreateFastTravelPoint("FastTravel_Underground_Depths", "area_2_depths", "Hollow Depths", "Area 2 Underground", new Vector3(0f, -17.85f, 62f), false, material));
        }

        static FastTravelPoint CreateFastTravelPoint(string name, string pointId, string displayName, string areaName, Vector3 position, bool unlockedByDefault, Material material)
        {
            // name/pointId identify the idol, displayName/areaName appear in UI, and position is the arrival location.
            GameObject pointObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pointObject.name = name;
            pointObject.transform.position = position;
            pointObject.transform.localScale = new Vector3(0.75f, 0.9f, 0.75f);
            ApplyMaterial(pointObject, material);

            Collider collider = pointObject.GetComponent<Collider>();
            collider.isTrigger = true;

            FastTravelPoint point = pointObject.AddComponent<FastTravelPoint>();
            point.pointId = pointId;
            point.displayName = displayName;
            point.areaName = areaName;
            point.unlockedByDefault = unlockedByDefault;
            point.arrivalPoint = pointObject.transform;
            return point;
        }

        static void CreateProgressionGate(string name, Vector3 position, Vector3 scale, Material material, Combatant[] requiredBosses)
        {
            // requiredBosses must all be dead before this physical gate disables itself.
            GameObject gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gate.name = name;
            gate.transform.position = position;
            gate.transform.localScale = scale;
            ApplyMaterial(gate, material);

            BossProgressionGate progressionGate = gate.AddComponent<BossProgressionGate>();
            progressionGate.gateName = name;
            progressionGate.requiredBosses = requiredBosses;
            progressionGate.gateColliders = gate.GetComponentsInChildren<Collider>();
            progressionGate.gateRenderers = gate.GetComponentsInChildren<Renderer>();
        }

        static void CreateUndergroundTransition(Material material)
        {
            // CreateUndergroundTransition teleports the player from Area 3 down to the Area 2 underground route.
            GameObject destination = new GameObject("Destination_Area2_Underground");
            destination.transform.position = new Vector3(0f, -17.8f, 62f);
            destination.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            GameObject trigger = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trigger.name = "Transition_Area3_To_Area2Underground";
            trigger.transform.position = new Vector3(96f, 1.4f, 112f);
            trigger.transform.localScale = new Vector3(16f, 2.8f, 5f);
            ApplyMaterial(trigger, material);

            Collider collider = trigger.GetComponent<Collider>();
            collider.isTrigger = true;

            AreaTeleportTrigger teleport = trigger.AddComponent<AreaTeleportTrigger>();
            teleport.destination = destination.transform;
            teleport.transitionName = "Area 3 to Area 2 Underground";
        }

        static void CreateAbyssKillVolume(string name, Vector3 position, Vector3 scale, Material material)
        {
            // The trigger cube is visible enough to mark danger during prototyping and kills any combatant entering it.
            GameObject abyss = GameObject.CreatePrimitive(PrimitiveType.Cube);
            abyss.name = name;
            abyss.transform.position = position;
            abyss.transform.localScale = scale;
            ApplyMaterial(abyss, material);

            Collider collider = abyss.GetComponent<Collider>();
            collider.isTrigger = true;

            AbyssKillVolume killVolume = abyss.AddComponent<AbyssKillVolume>();
            killVolume.warningName = name;
        }

        static void CreateEnvironmentLighting(Material flameMarkerMaterial)
        {
            // CreateEnvironmentLighting builds the sun, ambient/fog cycle, and warm interior lights.
            GameObject lightObject = new GameObject("Directional Light - DayNightSun");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            DayNightCycle cycle = lightObject.AddComponent<DayNightCycle>();
            cycle.sun = light;
            cycle.timeOfDay = 0.31f;
            cycle.dayLengthSeconds = 210f;
            cycle.ApplyLighting();

            RenderSettings.fog = true;
            RenderSettings.fogDensity = 0.018f;

            CreateTorchLight("Torch_Archive_Left", new Vector3(-22f, 3.2f, 82f), flameMarkerMaterial, 2.5f, new Color(1f, 0.52f, 0.22f));
            CreateTorchLight("Torch_Archive_Right", new Vector3(2f, 3.2f, 82f), flameMarkerMaterial, 2.5f, new Color(1f, 0.52f, 0.22f));
            CreateTorchLight("Torch_Archive_Altar", new Vector3(-10f, 3.3f, 101f), flameMarkerMaterial, 3.1f, new Color(0.85f, 0.45f, 1f));
            CreateTorchLight("Torch_BellMonastery_A", new Vector3(-68f, 4f, -35f), flameMarkerMaterial, 2.7f, new Color(1f, 0.55f, 0.2f));
            CreateTorchLight("Torch_BellMonastery_B", new Vector3(-48f, 4f, -35f), flameMarkerMaterial, 2.7f, new Color(1f, 0.55f, 0.2f));
        }

        static void CreateTorchLight(string name, Vector3 position, Material markerMaterial, float intensity, Color color)
        {
            // name/position place the torch, intensity/color tune the point light, and markerMaterial makes it visible.
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = name + "_Marker";
            marker.transform.position = position;
            marker.transform.localScale = Vector3.one * 0.35f;
            ApplyMaterial(marker, markerMaterial);

            GameObject lightObject = new GameObject(name);
            lightObject.transform.position = position;
            Light point = lightObject.AddComponent<Light>();
            point.type = LightType.Point;
            point.range = 12f;
            point.intensity = intensity;
            point.color = color;
            TorchLightFlicker flicker = lightObject.AddComponent<TorchLightFlicker>();
            flicker.baseIntensity = intensity;
            flicker.flickerAmount = 0.55f;
        }

        static void CreateTutorialTrigger(string name, Vector3 position, Vector3 scale, string title, string body, string key)
        {
            // title/body/key configure the popup, while position/scale define the invisible teaching volume.
            // Tutorial triggers are invisible volumes that show one-shot lessons through TutorialPopupSystem.
            GameObject triggerObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            triggerObject.name = name;
            triggerObject.transform.position = position;
            triggerObject.transform.localScale = scale;
            HideRenderer(triggerObject);

            Collider collider = triggerObject.GetComponent<Collider>();
            collider.isTrigger = true;

            TutorialTrigger trigger = triggerObject.AddComponent<TutorialTrigger>();
            trigger.key = key;
            trigger.title = title;
            trigger.body = body;
            trigger.duration = 5.5f;
        }

        static void ApplyMaterial(GameObject target, Material material)
        {
            // target is expected to be a primitive with a Renderer; material may be null-safe through the renderer check.
            // ApplyMaterial assigns a shared material to primitive renderers if one exists.
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        static void HideRenderer(GameObject target)
        {
            // target remains collidable/triggerable, but renderer.enabled false keeps helper volumes invisible.
            // HideRenderer keeps trigger and hitbox primitives active while making them invisible.
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.enabled = false;
            }
        }

        static void TrySetTag(GameObject target, string tag)
        {
            // target is tagged when the project contains tag; failures are swallowed for portable prototype setup.
            // TrySetTag avoids stopping the builder if a Unity project is missing the requested tag.
            try
            {
                target.tag = tag;
            }
            catch
            {
                // The builder keeps running even if a custom tag is not available.
            }
        }

        struct AnimationSet
        {
            public string idle;
            public string move;
            public string sprint;
            public string block;
            public string deflect;
            public string parry;
            public string hit;
            public string stagger;
            public string death;
            public string attack1;
            public string attack2;
            public string attack3;
            public string attack4;
            public string attack5;
            public string deathblowAttack;
            public string deathblowVictim;
            public string skillWhirlwind;
            public string skillIchimonji;
            public string skillAshinaCross;
            public string skillHighMonk;
        }
    }
}
