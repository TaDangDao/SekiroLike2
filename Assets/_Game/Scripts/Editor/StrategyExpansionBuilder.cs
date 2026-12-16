using System;
using System.Collections.Generic;
using System.IO;
using SekiroLike.AI;
using SekiroLike.Campaign;
using SekiroLike.CameraSystem;
using SekiroLike.Combat;
using SekiroLike.Core;
using SekiroLike.Inventory;
using SekiroLike.NPC;
using SekiroLike.Player;
using SekiroLike.Strategy;
using SekiroLike.UI;
using UnityEditor;
using UnityEngine;

namespace SekiroLike.EditorTools
{
    // StrategyExpansionBuilder generates all strategy data/prefabs in Edit mode and wires a playable vertical slice.
    public static class StrategyExpansionBuilder
    {
        const string Root = "Assets/_Game";
        const string StrategyRoot = Root + "/Strategy";
        const string PrefabRoot = Root + "/Prefabs/Strategy";
        const string VfxRoot = Root + "/Prefabs/VFX";
        const string StrategyScenePath = Root + "/Scenes/SekiroLike_StrategyCampaign.unity";
        const string CombatScenePath = Root + "/Scenes/SekiroLike_CombatPrototype.unity";
        const string StrategySceneName = "SekiroLike_StrategyCampaign";
        const string CombatSceneName = "SekiroLike_CombatPrototype";
        const string ExpansionRootName = "StrategyExpansion";
        const string StrategyLayerName = "Strategy";
        const string HexRoot = "Assets/Model3D/HexagonKit/FBX format/";
        const string TowerDefenseRoot = "Assets/Model3D/TowerDefense/FBX format/";
        const string HeroPrefabRoot = "Assets/Model3D/Heroes/Prefab/";
        const string HeroAlbedoPath = "Assets/Model3D/Heroes/Texture/DefaultPBR/Albedo.png";
        const string HexColormap = HexRoot + "Textures/colormap.png";
        const string TowerDefenseColormap = TowerDefenseRoot + "Textures/colormap.png";
        const int WorldMapColumns = 19;
        const int WorldMapRows = 17;
        const float WorldMapHexScale = 4.05f;
        const float WorldMapHexRowStep = WorldMapHexScale * 0.8660254f;
        const float DetailBuildHexScale = 6f;
        const float DetailBuildHexRowStep = DetailBuildHexScale * 0.8660254f;

        static readonly Vector3 IslandCenter = new Vector3(165f, 0f, -35f);
        static readonly Vector2Int[] DetailAxialDirections =
        {
            new Vector2Int(1, 0),
            new Vector2Int(1, -1),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0),
            new Vector2Int(-1, 1),
            new Vector2Int(0, 1)
        };

        static readonly Vector2Int[] DetailObstacleCells =
        {
            new Vector2Int(15, 7),
            new Vector2Int(15, 8),
            new Vector2Int(16, 8),
            new Vector2Int(17, 8),
            new Vector2Int(15, 9),
            new Vector2Int(16, 9)
        };

        static Material hexAtlasMaterial;
        static Material towerDefenseAtlasMaterial;

        [MenuItem("SekiroLike/Build Strategy Expansion In Active Scene")]
        public static void BuildInActiveScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Strategy expansion rebuild is waiting for Edit Mode. Exit Play Mode and the Codex autorun flag will retry.");
                return;
            }

            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != StrategyScenePath)
            {
                Debug.LogWarning("Open the strategy campaign scene before rebuilding its RTS board.");
                return;
            }
            GameObject player = GameObject.Find("Player");
            if (player == null)
            {
                Debug.LogError("Build the combat prototype scene first so the strategy boss duel can reference Player.");
                return;
            }

            BuildIntoScene(player);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(player.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(player.scene, StrategyScenePath);
            EnsureSceneInBuildSettings(StrategyScenePath);
            EnsureSceneInBuildSettings(CombatScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Strategy expansion generated in the active scene.");
        }

        [MenuItem("SekiroLike/Fix Strategy Visual Materials")]
        public static void FixStrategyVisualMaterials()
        {
            EnsureFolders();
            PrepareImportedArtAssets();
            hexAtlasMaterial = null;
            towerDefenseAtlasMaterial = null;
            GetHexAtlasMaterial();
            GetTowerDefenseAtlasMaterial();
            AssetDatabase.SaveAssets();
            Debug.Log("Strategy visual materials fixed: atlas textures are crisp/uncompressed/no-mipmap and use unlit colors.");
        }

        /// <summary>
        /// Creates or replaces the strategy vertical slice in the current scene using generated prefab assets only.
        /// </summary>
        public static void BuildIntoScene(GameObject player)
        {
            EnsureFolders();
            PrepareImportedArtAssets();
            ConfigureStrategyRenderSettings();

            GameObject existing = GameObject.Find(ExpansionRootName);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing);
            }

            Material blue = CreateMaterial("MAT_StrategyPlayer", new Color(0.16f, 0.46f, 0.9f));
            Material red = CreateMaterial("MAT_StrategyEnemy", new Color(0.72f, 0.12f, 0.1f));
            Material wood = CreateMaterial("MAT_StrategyWood", new Color(0.44f, 0.25f, 0.1f));
            Material stone = CreateMaterial("MAT_StrategyStone", new Color(0.35f, 0.38f, 0.42f));
            Material gold = CreateMaterial("MAT_StrategyGold", new Color(1f, 0.62f, 0.08f));
            Material grass = CreateMaterial("MAT_StrategyGround", new Color(0.16f, 0.32f, 0.16f));
            Material voidMaterial = CreateMaterial("MAT_StrategyVoid", new Color(0.035f, 0.045f, 0.055f));

            GameObject soldierPrefab = CreateSoldierPrefab("ArmyUnit", HeroPrefabRoot + "ModularCharacters/MC01.prefab", Root + "/Animations/SwordAndShieldPrototype.controller", HeroPrefabRoot + "Weapons/OHS03_Sword.prefab", HeroPrefabRoot + "Weapons/Shield01.prefab", blue);
            GameObject yariPrefab = CreateSoldierPrefab("ArmyUnit_Yari", HeroPrefabRoot + "ModularCharacters/MC03.prefab", Root + "/Animations/SpearPrototype.controller", HeroPrefabRoot + "Weapons/Spear01.prefab", null, blue);
            GameObject yumiPrefab = CreateSoldierPrefab("ArmyUnit_Yumi", HeroPrefabRoot + "ModularCharacters/MC05.prefab", Root + "/Animations/BowPrototype.controller", null, HeroPrefabRoot + "Weapons/Bows.prefab", blue);
            GameObject projectilePrefab = CreateProjectilePrefab(gold);

            UnitDefinition ashigaruDefinition = CreateAshigaruDefinition(soldierPrefab);
            UnitDefinition yariDefinition = CreateYariDefinition(yariPrefab);
            UnitDefinition yumiDefinition = CreateYumiDefinition(yumiPrefab);

            BuildingDefinition townHallDefinition = CreateTownHallDefinition();
            BuildingDefinition farmDefinition = CreateFarmDefinition();
            BuildingDefinition lumberMillDefinition = CreateLumberMillDefinition();
            BuildingDefinition quarryDefinition = CreateQuarryDefinition();
            BuildingDefinition barracksDefinition = CreateBarracksDefinition();
            BuildingDefinition towerDefinition = CreateTowerDefinition();
            BuildingDefinition wallDefinition = CreateWallDefinition();

            GameObject townHallPrefab = CreateBuildingPrefab("TownHall", BuildingKind.TownHall, townHallDefinition, wood, stone, gold);
            GameObject farmPrefab = CreateBuildingPrefab("Farm", BuildingKind.Farm, farmDefinition, wood, grass, gold);
            GameObject lumberMillPrefab = CreateBuildingPrefab("LumberMill", BuildingKind.LumberMill, lumberMillDefinition, wood, grass, gold);
            GameObject quarryPrefab = CreateBuildingPrefab("Quarry", BuildingKind.Quarry, quarryDefinition, stone, wood, gold);
            GameObject barracksPrefab = CreateBuildingPrefab("Barracks", BuildingKind.Barracks, barracksDefinition, wood, stone, red);
            GameObject towerPrefab = CreateBuildingPrefab("GuardTower", BuildingKind.GuardTower, towerDefinition, wood, stone, blue);
            GameObject wallPrefab = CreateBuildingPrefab("Wall", BuildingKind.Wall, wallDefinition, stone, wood, gold);

            GameObject root = new GameObject(ExpansionRootName);
            GameObject regionDetailRoot = new GameObject("RegionDetailRoot");
            regionDetailRoot.transform.SetParent(root.transform, false);
            GameObject worldMapRoot = new GameObject("WorldMapRoot");
            worldMapRoot.transform.SetParent(root.transform, false);
            Vector3 playerBase = IslandCenter + new Vector3(-18f, 0.5f, -37f);
            Vector3 enemyBase = IslandCenter + new Vector3(-55f, 0.5f, -55f);
            CreatePrimitive("StrategyVoidBoard", PrimitiveType.Cube, IslandCenter + Vector3.down * 0.56f, new Vector3(142f, 0.88f, 150f), voidMaterial, regionDetailRoot.transform);
            RegionDetailHexCell[] detailCells = CreateDetailTerrainSetDressing(regionDetailRoot.transform, grass, stone, wood, playerBase);

            GameObject systems = new GameObject("StrategySystems");
            systems.transform.SetParent(root.transform, false);
            ResourceWallet wallet = systems.AddComponent<ResourceWallet>();
            SceneTransitionController transition = systems.AddComponent<SceneTransitionController>();
            transition.transitionTitle = "Chuyen canh";
            wallet.startingResources = new[]
            {
                new ResourceAmount(ResourceKind.Gold, 700),
                new ResourceAmount(ResourceKind.Wood, 650),
                new ResourceAmount(ResourceKind.Food, 500),
                new ResourceAmount(ResourceKind.Stone, 400)
            };

            ArmyDeploymentController deployment = systems.AddComponent<ArmyDeploymentController>();
            deployment.baseMaxPopulation = 14;
            PrefabPool soldierPool = AddPool(systems, "PlayerArmyPool", soldierPrefab, 18, true);
            PrefabPool yariPool = AddPool(systems, "PlayerYariPool", yariPrefab, 14, true);
            PrefabPool yumiPool = AddPool(systems, "PlayerYumiPool", yumiPrefab, 14, true);
            PrefabPool raidPool = AddPool(systems, "EnemyRaidPool", soldierPrefab, 14, true);
            PrefabPool enemyYumiPool = AddPool(systems, "EnemyYumiPool", yumiPrefab, 10, true);
            PrefabPool projectilePool = AddPool(systems, "TowerProjectilePool", projectilePrefab, 40, true);
            AddCombatEffects(systems);

            HexBuildSlot[] buildSlots = CreatePlayerBuildSlots(playerBase, regionDetailRoot.transform);
            BuildingController townHall = CreateStarterBuilding(townHallPrefab, "TownHall_Player", buildSlots, new Vector2Int(9, 10), 3, wallet, regionDetailRoot.transform);
            townHall.canBeDemolished = false;
            BuildingController farm = CreateStarterBuilding(farmPrefab, "Farm_Player", buildSlots, new Vector2Int(8, 11), 2, wallet, regionDetailRoot.transform);
            BuildingController barracks = CreateStarterBuilding(barracksPrefab, "Barracks_Player", buildSlots, new Vector2Int(10, 12), 2, wallet, regionDetailRoot.transform);
            BuildingController tower = CreateStarterBuilding(towerPrefab, "GuardTower_Player", buildSlots, new Vector2Int(8, 9), 1, wallet, regionDetailRoot.transform);
            DefenseTower towerComponent = tower != null ? tower.GetComponent<DefenseTower>() : null;
            if (towerComponent != null)
            {
                towerComponent.projectilePool = projectilePool;
            }

            Transform rallyPoint = CreateMarker("ArmyRallyPoint", playerBase + new Vector3(13f, 0f, 10f), regionDetailRoot.transform);
            deployment.rallyPoint = rallyPoint;
            BarracksTrainer trainer = barracks.GetComponent<BarracksTrainer>();
            trainer.wallet = wallet;
            trainer.units = new[] { ashigaruDefinition, yariDefinition, yumiDefinition };
            trainer.unitPools = new[] { soldierPool, yariPool, yumiPool };
            trainer.projectilePool = projectilePool;
            trainer.deployment = deployment;
            trainer.building = barracks;

            ResourceProducer townHallProducer = townHall.GetComponent<ResourceProducer>();
            townHallProducer.wallet = wallet;
            ResourceProducer farmProducer = farm.GetComponent<ResourceProducer>();
            farmProducer.wallet = wallet;

            TerritoryController territory = CreateEnemyTerritory(enemyBase, wallet, regionDetailRoot.transform, red, blue, wood, stone);
            BossSiegeEncounter siege = CreateSiegeEncounter(enemyBase, player, territory, regionDetailRoot.transform, red, gold);
            deployment.assaultTarget = siege.transform;

            Vector3 gatePos = siege.transform.position;
            BuildingController enemyKeep = CreateEnemyStructure(townHallPrefab, "EnemyKeep_IronGate", gatePos + new Vector3(0f, 0f, 8f), regionDetailRoot.transform, projectilePool);
            BuildingController enemyTowerLeft = CreateEnemyStructure(towerPrefab, "EnemyTower_Left", gatePos + new Vector3(-8f, 0f, 2.5f), regionDetailRoot.transform, projectilePool);
            BuildingController enemyTowerRight = CreateEnemyStructure(towerPrefab, "EnemyTower_Right", gatePos + new Vector3(8f, 0f, 2.5f), regionDetailRoot.transform, projectilePool);

            RaidSpawner raids = CreateRaidSpawner(enemyBase + new Vector3(0f, 0f, -13f), playerBase + new Vector3(0f, 0f, 0f), raidPool, regionDetailRoot.transform);
            raids.firstWaveDelay = 8f;
            raids.waveInterval = 24f;
            raids.archerPool = enemyYumiPool;
            raids.projectilePool = projectilePool;
            raids.meleeDefinition = ashigaruDefinition;
            raids.archerDefinition = yumiDefinition;
            raids.townHall = townHall;
            raids.enemyKeep = enemyKeep;
            raids.enemyStructures = new[] { enemyKeep, enemyTowerLeft, enemyTowerRight };
            Camera regionDetailCamera = CreateRegionDetailCamera(playerBase, regionDetailRoot.transform, out StrategyRtsCameraController rtsCameraController);

            StrategyCommandUI ui = systems.AddComponent<StrategyCommandUI>();
            ui.wallet = wallet;
            ui.buildings = new[] { townHall, farm, barracks, tower };
            ui.barracks = new[] { trainer };
            ui.deployment = deployment;
            ui.siege = siege;

            HexBuildingPlacementController placement = systems.AddComponent<HexBuildingPlacementController>();
            placement.visible = false;
            placement.wallet = wallet;
            placement.placementCamera = regionDetailCamera;
            placement.buildingParent = regionDetailRoot.transform;
            placement.slots = buildSlots;
            placement.options = CreateBuildOptions(townHallPrefab, farmPrefab, lumberMillPrefab, quarryPrefab, barracksPrefab, towerPrefab, wallPrefab);
            placement.defaultUnits = new[] { ashigaruDefinition, yariDefinition, yumiDefinition };
            placement.defaultUnitPools = new[] { soldierPool, yariPool, yumiPool };
            placement.deployment = deployment;
            placement.projectilePool = projectilePool;
            placement.strategyUI = ui;

            Transform homeEntryPoint = CreateMarker("HomeRegionEntryPoint", playerBase + new Vector3(-14f, 0f, -12f), regionDetailRoot.transform);
            homeEntryPoint.rotation = Quaternion.Euler(0f, 45f, 0f);
            CreateCampaignWorldMap(worldMapRoot.transform, regionDetailRoot, territory, siege, homeEntryPoint, out Camera mapCamera, out CampaignWorldMapController mapController, out WorldMapRegion[] mapRegions);
            RegionDetailMapController detailMap = systems.AddComponent<RegionDetailMapController>();
            detailMap.terrainCells = detailCells;
            detailMap.buildSlots = buildSlots;
            detailMap.placement = placement;
            detailMap.regionCamera = regionDetailCamera;
            detailMap.rtsCamera = rtsCameraController;
            detailMap.showFullDetailTerrainForOwnedRegions = true;
            detailMap.obstacleCells = DetailObstacleCells;
            detailMap.boundaryRadius = DetailBuildHexScale * 0.565f;
            detailMap.boundaryHeightOffset = 1.18f;
            detailMap.boundaryWidth = 0.52f;
            ConfigureCampaignFlow(systems, player, wallet, new[] { townHall, farm, barracks, tower }, new[] { trainer }, deployment, ui, placement, detailMap, transition, regionDetailCamera, rtsCameraController, mapController, mapRegions, worldMapRoot, regionDetailRoot, mapCamera, homeEntryPoint);

            int strategyLayer = EnsureLayer(StrategyLayerName);
            if (strategyLayer >= 0)
            {
                SetLayerRecursive(root, strategyLayer);
                mapCamera.cullingMask = 0;
                regionDetailCamera.cullingMask = 1 << strategyLayer;
            }

            Selection.activeGameObject = root;
            EditorUtility.SetDirty(root);
        }

        static void ConfigureCampaignFlow(GameObject systems, GameObject player, ResourceWallet wallet, BuildingController[] buildings, BarracksTrainer[] barracks, ArmyDeploymentController deployment, StrategyCommandUI ui, HexBuildingPlacementController placement, RegionDetailMapController detailMap, SceneTransitionController transition, Camera regionDetailCamera, StrategyRtsCameraController rtsCameraController, CampaignWorldMapController mapController, WorldMapRegion[] regions, GameObject worldMapRoot, GameObject regionDetailRoot, Camera mapCamera, Transform homeEntryPoint)
        {
            CampaignGameFlowController flow = systems.AddComponent<CampaignGameFlowController>();
            flow.wallet = wallet;
            flow.buildings = buildings;
            flow.barracks = barracks;
            flow.deployment = deployment;
            flow.strategyCommandUI = ui;
            flow.buildingPlacement = placement;
            flow.regionDetailMap = detailMap;
            flow.sceneTransition = transition;
            flow.loadCombatInSeparateScene = true;
            flow.combatSceneName = CombatSceneName;
            flow.strategySceneName = StrategySceneName;
            flow.worldMap = mapController;
            flow.regions = regions;
            flow.worldMapRoot = worldMapRoot;
            flow.regionDetailRoot = regionDetailRoot;
            flow.mapCamera = mapCamera;
            flow.regionDetailCamera = regionDetailCamera;
            flow.regionDetailCameraController = rtsCameraController;
            flow.defaultRegionEntryPoint = homeEntryPoint;

            if (player != null)
            {
                flow.inventory = player.GetComponent<PlayerInventory>();
                flow.gameplayBehaviours = new MonoBehaviour[]
                {
                    player.GetComponent<PlayerInputHandler>(),
                    player.GetComponent<PlayerMovement>(),
                    player.GetComponent<PlayerCombat>(),
                    player.GetComponent<LockOnController>(),
                    player.GetComponent<GrapplingHookController>(),
                    player.GetComponent<PlayerInteraction>()
                };
            }

            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                mainCamera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            }

            flow.gameplayCamera = mainCamera;
            flow.thirdPersonCamera = mainCamera != null ? mainCamera.GetComponent<ThirdPersonCamera>() : null;
            DebugCombatUI combatUi = UnityEngine.Object.FindFirstObjectByType<DebugCombatUI>();
            flow.combatHudRoot = combatUi != null ? combatUi.gameObject : null;
        }

        static int EnsureLayer(string layerName)
        {
            int existingLayer = LayerMask.NameToLayer(layerName);
            if (existingLayer >= 0)
            {
                return existingLayer;
            }

            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layer.stringValue))
                {
                    layer.stringValue = layerName;
                    tagManager.ApplyModifiedProperties();
                    return i;
                }
            }

            Debug.LogWarning("No free Unity layer slot is available for the Strategy camera mask.");
            return -1;
        }

        static void SetLayerRecursive(GameObject root, int layer)
        {
            if (root == null || layer < 0)
            {
                return;
            }

            root.layer = layer;
            foreach (Transform child in root.transform)
            {
                SetLayerRecursive(child.gameObject, layer);
            }
        }

        static Camera CreateRegionDetailCamera(Vector3 playerBase, Transform parent, out StrategyRtsCameraController controller)
        {
            GameObject cameraObject = new GameObject("RegionDetailRtsCamera");
            cameraObject.transform.SetParent(parent, false);
            cameraObject.transform.position = playerBase + new Vector3(0f, 48f, 0f);
            cameraObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 24f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 120f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.12f, 0.14f, 1f);
            camera.depth = 8f;
            camera.enabled = false;

            controller = cameraObject.AddComponent<StrategyRtsCameraController>();
            controller.targetCamera = camera;
            controller.inputEnabled = false;
            controller.minBounds = new Vector2(playerBase.x - 58f, playerBase.z - 48f);
            controller.maxBounds = new Vector2(playerBase.x + 34f, playerBase.z + 40f);
            controller.minZoom = 14f;
            controller.maxZoom = 38f;
            controller.dragPanSpeed = 0.032f;
            controller.keyboardPanSpeed = 26f;
            return camera;
        }

        static HexBuildingPlacementController.BuildOption[] CreateBuildOptions(
            GameObject townHallPrefab, GameObject farmPrefab, GameObject lumberMillPrefab,
            GameObject quarryPrefab, GameObject barracksPrefab, GameObject towerPrefab, GameObject wallPrefab)
        {
            Texture2D iconAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>(HexColormap) ?? AssetDatabase.LoadAssetAtPath<Texture2D>(TowerDefenseColormap);
            return new[]
            {
                BuildOption("Town Hall", BuildingKind.TownHall, townHallPrefab, new Color(0.95f, 0.68f, 0.28f), iconAtlas, Cost(260, 220, 0, 120), 3),
                BuildOption("Farm", BuildingKind.Farm, farmPrefab, new Color(0.45f, 0.95f, 0.28f), iconAtlas, Cost(80, 140, 0, 0), 2),
                BuildOption("Lumber Mill", BuildingKind.LumberMill, lumberMillPrefab, new Color(0.42f, 0.78f, 0.36f), iconAtlas, Cost(60, 90, 0, 40), 1),
                BuildOption("Quarry", BuildingKind.Quarry, quarryPrefab, new Color(0.68f, 0.72f, 0.8f), iconAtlas, Cost(80, 110, 0, 20), 1),
                BuildOption("Barracks", BuildingKind.Barracks, barracksPrefab, new Color(0.95f, 0.36f, 0.28f), iconAtlas, Cost(180, 180, 60, 40), 2),
                BuildOption("Guard Tower", BuildingKind.GuardTower, towerPrefab, new Color(0.38f, 0.62f, 1f), iconAtlas, Cost(160, 140, 0, 160), 1),
                BuildOption("Wall", BuildingKind.Wall, wallPrefab, new Color(0.75f, 0.75f, 0.78f), iconAtlas, Cost(20, 60, 0, 80), 1)
            };
        }

        static HexBuildingPlacementController.BuildOption BuildOption(string displayName, BuildingKind kind, GameObject prefab, Color tint, Texture2D icon, ResourceAmount[] cost, int footprintCells)
        {
            return new HexBuildingPlacementController.BuildOption
            {
                displayName = displayName,
                kind = kind,
                prefab = prefab,
                icon = icon,
                iconTint = tint,
                buildCost = cost,
                footprintCells = footprintCells
            };
        }

        static BuildingController CreateStarterBuilding(GameObject prefab, string name, HexBuildSlot[] slots, Vector2Int anchorCoordinate, int footprintCells, ResourceWallet wallet, Transform parent)
        {
            List<HexBuildSlot> footprint = new List<HexBuildSlot>(3);
            HexBuildSlot anchor = FindBuildSlotByMapCoordinate(slots, anchorCoordinate);
            if (!TryGetEditorFootprint(anchor, slots, footprintCells, footprint))
            {
                Debug.LogWarning("Could not reserve starter footprint for " + name + " at " + anchorCoordinate + ". Falling back to the anchor slot only.");
                footprint.Clear();
                if (anchor != null)
                {
                    footprint.Add(anchor);
                }
            }

            Vector3 position = GetEditorFootprintCenter(footprint);
            BuildingController building = CreateBuildingInstance(prefab, name, position, wallet, parent);
            building.OccupiedSlots.Clear();
            building.OccupiedSlots.AddRange(footprint);
            for (int i = 0; i < footprint.Count; i++)
            {
                footprint[i].Place(building);
            }

            return building;
        }

        static BuildingController CreateEnemyStructure(GameObject prefab, string name, Vector3 position, Transform parent, PrefabPool projectilePool)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.SetParent(parent, true);
            instance.transform.position = position;
            BuildingController building = instance.GetComponent<BuildingController>();
            building.SetTeam(Team.Enemy);
            building.canBeDemolished = false;

            ResourceProducer producer = instance.GetComponent<ResourceProducer>();
            if (producer != null)
            {
                producer.enabled = false;
            }

            BarracksTrainer trainer = instance.GetComponent<BarracksTrainer>();
            if (trainer != null)
            {
                trainer.enabled = false;
            }

            DefenseTower tower = instance.GetComponent<DefenseTower>();
            if (tower != null)
            {
                tower.ownerTeam = Team.Enemy;
                tower.projectilePool = projectilePool;
            }

            return building;
        }

        static bool TryGetEditorFootprint(HexBuildSlot origin, HexBuildSlot[] slots, int requestedCells, List<HexBuildSlot> results)
        {
            results.Clear();
            if (origin == null || origin.IsOccupied)
            {
                return false;
            }

            results.Add(origin);
            int cells = Mathf.Clamp(requestedCells, 1, 3);
            if (cells == 1)
            {
                return true;
            }

            if (cells == 2)
            {
                for (int i = 0; i < DetailAxialDirections.Length; i++)
                {
                    HexBuildSlot neighbor = FindBuildSlot(slots, origin.gridCoordinate + DetailAxialDirections[i]);
                    if (neighbor != null && !neighbor.IsOccupied)
                    {
                        results.Add(neighbor);
                        return true;
                    }
                }

                results.Clear();
                return false;
            }

            for (int i = 0; i < DetailAxialDirections.Length; i++)
            {
                HexBuildSlot first = FindBuildSlot(slots, origin.gridCoordinate + DetailAxialDirections[i]);
                HexBuildSlot second = FindBuildSlot(slots, origin.gridCoordinate + DetailAxialDirections[(i + 1) % DetailAxialDirections.Length]);
                if (first != null && !first.IsOccupied && second != null && !second.IsOccupied)
                {
                    results.Add(first);
                    results.Add(second);
                    return true;
                }
            }

            results.Clear();
            return false;
        }

        static HexBuildSlot FindBuildSlot(HexBuildSlot[] slots, Vector2Int coordinate)
        {
            if (slots == null)
            {
                return null;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && slots[i].gridCoordinate == coordinate)
                {
                    return slots[i];
                }
            }

            return null;
        }

        static HexBuildSlot FindBuildSlotByMapCoordinate(HexBuildSlot[] slots, Vector2Int coordinate)
        {
            if (slots == null)
            {
                return null;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && slots[i].mapCoordinate == coordinate)
                {
                    return slots[i];
                }
            }

            return null;
        }

        static Vector3 GetEditorFootprintCenter(List<HexBuildSlot> footprint)
        {
            if (footprint == null || footprint.Count == 0)
            {
                return Vector3.zero;
            }

            Vector3 sum = Vector3.zero;
            for (int i = 0; i < footprint.Count; i++)
            {
                sum += footprint[i].BuildPosition;
            }

            return sum / footprint.Count;
        }

        static HexBuildSlot[] CreatePlayerBuildSlots(Vector3 playerBase, Transform parent)
        {
            GameObject slotsRoot = new GameObject("PlayerHexBuildSlots");
            slotsRoot.transform.SetParent(parent, false);

            var mesh = CreateHexOverlayMesh(DetailBuildHexScale * 0.575f);
            var material = CreateTransparentMaterial("MAT_BuildSlot_0", new Color(0.2f, 0.9f, 0.45f), 0.08f);
            HexBuildSlot[] slots = new HexBuildSlot[WorldMapColumns * WorldMapRows];
            int index = 0;
            for (int row = 0; row < WorldMapRows; row++)
            {
                for (int column = 0; column < WorldMapColumns; column++)
                {
                    Vector2Int mapCoordinate = new Vector2Int(column, row);
                    Vector2Int axialCoordinate = OffsetToAxial(mapCoordinate);
                    Vector3 position = GetDetailMapWorldPosition(playerBase, column, row, 0.58f);
                    slots[index] = CreateBuildSlot("BuildHex_" + column + "_" + row, position, slotsRoot.transform, mesh, material, axialCoordinate, mapCoordinate);
                    index++;
                }
            }

            return slots;
        }

        static Vector3 DetailHexToWorld(Vector3 center, int q, int r, float y)
        {
            return new Vector3(center.x + (q + r * 0.5f) * DetailBuildHexScale, y, center.z + r * DetailBuildHexRowStep);
        }

        static Vector3 GetDetailMapWorldPosition(Vector3 playerBase, int column, int row, float y)
        {
            const int homeColumn = 9;
            const int homeRow = 10;
            Vector3 homeGroundAnchor = new Vector3(playerBase.x, 0f, playerBase.z);
            Vector3 detailMapCenter = homeGroundAnchor - DetailMapCellOffset(homeColumn, homeRow, 0f);
            return detailMapCenter + DetailMapCellOffset(column, row, y);
        }

        static Vector2Int OffsetToAxial(Vector2Int offsetCoordinate)
        {
            int q = offsetCoordinate.x - (offsetCoordinate.y - (offsetCoordinate.y & 1)) / 2;
            return new Vector2Int(q, offsetCoordinate.y);
        }

        static Vector2Int AxialToOffset(Vector2Int axialCoordinate)
        {
            int column = axialCoordinate.x + (axialCoordinate.y - (axialCoordinate.y & 1)) / 2;
            return new Vector2Int(column, axialCoordinate.y);
        }

        static HexBuildSlot CreateBuildSlot(string name, Vector3 position, Transform parent, Mesh mesh, Material material, Vector2Int axialCoordinate, Vector2Int mapCoordinate)
        {
            GameObject slotObject = new GameObject(name);
            slotObject.transform.SetParent(parent, false);
            slotObject.transform.position = position;

            MeshFilter filter = slotObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            MeshRenderer renderer = slotObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.enabled = false;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            MeshCollider collider = slotObject.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;

            Transform anchor = CreateMarker("BuildAnchor", new Vector3(0f, -0.08f, 0f), slotObject.transform, true);
            HexBuildSlot slot = slotObject.AddComponent<HexBuildSlot>();
            slot.gridCoordinate = axialCoordinate;
            slot.mapCoordinate = mapCoordinate;
            slot.buildAnchor = anchor;
            slot.renderers = new Renderer[] { renderer };
            slot.emptyColor = new Color(0.18f, 1f, 0.7f, 0.2f);
            slot.hoverColor = new Color(1f, 0.9f, 0.18f, 0.62f);
            slot.occupiedColor = new Color(0.26f, 0.68f, 1f, 0.2f);

            GameObject outline = CreateHexLineObject(
                "BuildSlotInteractOutline",
                slotObject.transform,
                new Vector3(0f, 0.13f, 0f),
                DetailBuildHexScale * 0.555f,
                CreateLineMaterial("MAT_DetailBuildHex_Interactable", new Color(0.08f, 1f, 0.86f, 1f)),
                0.12f,
                true);
            slot.outlineVisual = outline;
            slot.showOutlineWhenIdle = false;
            if (outline != null)
            {
                outline.SetActive(false);
            }

            return slot;
        }

        static RegionDetailHexCell[] CreateDetailTerrainSetDressing(Transform parent, Material grass, Material stone, Material wood, Vector3 playerBase)
        {
            return CreateDetailHexRegionTerrain(parent, playerBase);
        }

        static RegionDetailHexCell[] CreateDetailHexRegionTerrain(Transform parent, Vector3 playerBase)
        {
            string[] rows =
            {
                "WWWSSMMMMMSSSWWWWWW",
                "WWSSSMMFFMSSGGWWWWW",
                "WSSSFFFFFGGGGGGWWWW",
                "WGGGFFFFFFGGGGGWWWW",
                "GGGGFFFFHHHGGGGGWWW",
                "GGGFFFFFFHHHGGGDDDW",
                "WGGFFFFFGGGGDDDDDDD",
                "WWGGFFFGGGGDDDXDDDD",
                "WWWGGGGAAAADDDXXXDD",
                "WWWGGGAAAAAAADDXXDD",
                "WWWWGGGAAAAAGGDDDDD",
                "WWWWWGGGGGGGGDDDDDW",
                "WWWWGGGFFFFGGGDDWWW",
                "WWWGGGFFFFFFGGGWWWW",
                "WWWWGGFFFFFGGGGWWWW",
                "WWWWWWGGGGGGGWWWWWW",
                "WWWWWWWWGGGWWWWWWWW"
            };

            GameObject terrainRoot = new GameObject("RegionDetailHexTerrain");
            terrainRoot.transform.SetParent(parent, false);

            List<RegionDetailHexCell> cells = new List<RegionDetailHexCell>(WorldMapColumns * WorldMapRows);
            for (int row = 0; row < rows.Length; row++)
            {
                for (int column = 0; column < rows[row].Length; column++)
                {
                    char tileCode = rows[row][column];
                    string asset = GetWorldMapBiomeAsset(tileCode, column, row);
                    Vector3 position = GetDetailMapWorldPosition(playerBase, column, row, 0.04f);
                    GameObject tile = CreateModel(HexRoot + asset, "DetailHex_" + column + "_" + row, terrainRoot.transform, position, Vector3.zero, Vector3.one * DetailBuildHexScale, false);
                    if (tile != null)
                    {
                        tile.isStatic = true;
                        RegionDetailHexCell cell = tile.AddComponent<RegionDetailHexCell>();
                        cell.mapCoordinate = new Vector2Int(column, row);
                        cells.Add(cell);
                    }
                }
            }

            return cells.ToArray();
        }

        static Vector3 DetailMapCellOffset(int column, int row, float y)
        {
            float centerColumn = (WorldMapColumns - 1) * 0.5f;
            float centerRow = (WorldMapRows - 1) * 0.5f;
            float rowOffset = (row & 1) == 1 ? 0.5f : 0f;
            return new Vector3((column - centerColumn + rowOffset) * DetailBuildHexScale, y, (row - centerRow) * DetailBuildHexRowStep);
        }

        static Vector3 HexCellToWorld(Vector3 mapCenter, int column, int row, float y)
        {
            float centerColumn = (WorldMapColumns - 1) * 0.5f;
            float centerRow = (WorldMapRows - 1) * 0.5f;
            float rowOffset = (row & 1) == 1 ? 0.5f : 0f;
            return mapCenter + new Vector3((column - centerColumn + rowOffset) * WorldMapHexScale, y, (row - centerRow) * WorldMapHexRowStep);
        }

        static string GetWorldMapBiomeAsset(char tileCode, int column, int row)
        {
            switch (tileCode)
            {
                case 'W':
                    return (column + row) % 5 == 0 ? "water-rocks.fbx" : "water.fbx";
                case 'S':
                    return (column + row) % 3 == 0 ? "stone-hill.fbx" : "stone.fbx";
                case 'M':
                    return "stone-mountain.fbx";
                case 'F':
                    return "grass-forest.fbx";
                case 'H':
                    return "grass-hill.fbx";
                case 'A':
                    return (column + row) % 4 == 0 ? "dirt-lumber.fbx" : "sand.fbx";
                case 'D':
                    return (column + row) % 4 == 0 ? "sand.fbx" : "sand-desert.fbx";
                case 'X':
                    return "sand-rocks.fbx";
                default:
                    return (column + row) % 7 == 0 ? "grass-hill.fbx" : "grass.fbx";
            }
        }

        static void CreateCampaignWorldMap(Transform parent, GameObject detailRoot, TerritoryController ironGateTerritory, BossSiegeEncounter ironGateSiege, Transform homeEntryPoint, out Camera mapCamera, out CampaignWorldMapController mapController, out WorldMapRegion[] regions)
        {
            Vector3 mapCenter = IslandCenter + new Vector3(0f, 0f, -102f);
            WorldMapRegion home = CreateMapRegion("home_keep", "Ashen Keep", Team.Player, HexCellToWorld(mapCenter, 9, 10, 0.35f), detailRoot, null, null, homeEntryPoint, parent);
            WorldMapRegion ironGate = CreateMapRegion("iron_gate", "Iron Gate Citadel", Team.Enemy, HexCellToWorld(mapCenter, 7, 7, 0.35f), detailRoot, ironGateTerritory, ironGateSiege, homeEntryPoint, parent);
            WorldMapRegion highlands = CreateMapRegion("storm_highlands", "Storm Highlands", Team.Enemy, HexCellToWorld(mapCenter, 10, 3, 0.35f), detailRoot, null, null, homeEntryPoint, parent);
            WorldMapRegion frostPass = CreateMapRegion("frost_pass", "Frost Pass", Team.Enemy, HexCellToWorld(mapCenter, 3, 2, 0.35f), detailRoot, null, null, homeEntryPoint, parent);
            WorldMapRegion westernForest = CreateMapRegion("western_forest", "Western Forest", Team.Enemy, HexCellToWorld(mapCenter, 2, 9, 0.35f), detailRoot, null, null, homeEntryPoint, parent);
            WorldMapRegion desertMarch = CreateMapRegion("desert_march", "Desert March", Team.Enemy, HexCellToWorld(mapCenter, 15, 8, 0.35f), detailRoot, null, null, homeEntryPoint, parent);
            WorldMapRegion easternShoals = CreateMapRegion("eastern_shoals", "Eastern Shoals", Team.Enemy, HexCellToWorld(mapCenter, 15, 2, 0.35f), detailRoot, null, null, homeEntryPoint, parent);
            WorldMapRegion southernCoast = CreateMapRegion("southern_coast", "Southern Coast", Team.Enemy, HexCellToWorld(mapCenter, 6, 14, 0.35f), detailRoot, null, null, homeEntryPoint, parent);

            GameObject cameraObject = new GameObject("CampaignMapCamera");
            cameraObject.transform.SetParent(parent, false);
            cameraObject.transform.position = mapCenter + new Vector3(0f, 54f, 0f);
            cameraObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            mapCamera = cameraObject.AddComponent<Camera>();
            mapCamera.orthographic = true;
            mapCamera.orthographicSize = 24.5f;
            mapCamera.nearClipPlane = 0.1f;
            mapCamera.farClipPlane = 120f;
            mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = new Color(0.08f, 0.12f, 0.14f, 1f);
            mapCamera.depth = 10f;

            mapController = cameraObject.AddComponent<CampaignWorldMapController>();
            mapController.mapCamera = mapCamera;
            mapController.dragStartThreshold = 4f;
            regions = new[] { home, ironGate, highlands, frostPass, westernForest, desertMarch, easternShoals, southernCoast };
            ExpandWorldMapRegionCoverage(regions);
            mapController.regions = regions;
        }

        static void ExpandWorldMapRegionCoverage(WorldMapRegion[] regions)
        {
            if (regions == null || regions.Length == 0)
            {
                return;
            }

            Vector2Int[] seeds = new Vector2Int[regions.Length];
            for (int i = 0; i < regions.Length; i++)
            {
                seeds[i] = GetExpandedRegionSeed(regions[i]);
            }

            HashSet<Vector2Int> obstacles = new HashSet<Vector2Int>(DetailObstacleCells);
            List<Vector2Int>[] buckets = new List<Vector2Int>[regions.Length];
            for (int i = 0; i < buckets.Length; i++)
            {
                buckets[i] = new List<Vector2Int>(WorldMapColumns * WorldMapRows / regions.Length);
            }

            for (int row = 0; row < WorldMapRows; row++)
            {
                for (int column = 0; column < WorldMapColumns; column++)
                {
                    Vector2Int cell = new Vector2Int(column, row);
                    if (obstacles.Contains(cell))
                    {
                        continue;
                    }

                    int ownerIndex = FindNearestSeed(cell, seeds);
                    if (ownerIndex >= 0 && ownerIndex < buckets.Length)
                    {
                        buckets[ownerIndex].Add(cell);
                    }
                }
            }

            for (int i = 0; i < regions.Length; i++)
            {
                regions[i].provinceCells = buckets[i].ToArray();
            }
        }

        static Vector2Int GetExpandedRegionSeed(WorldMapRegion region)
        {
            if (region == null)
            {
                return Vector2Int.zero;
            }

            switch (region.regionId)
            {
                case "home_keep":
                    return new Vector2Int(9, 10);
                case "iron_gate":
                    return new Vector2Int(7, 7);
                case "storm_highlands":
                    return new Vector2Int(10, 3);
                case "frost_pass":
                    return new Vector2Int(3, 2);
                case "western_forest":
                    return new Vector2Int(2, 9);
                case "desert_march":
                    return new Vector2Int(16, 10);
                case "eastern_shoals":
                    return new Vector2Int(15, 2);
                case "southern_coast":
                    return new Vector2Int(6, 14);
                default:
                    Vector2Int[] cells = region.GetProvinceCells();
                    return cells.Length > 0 ? cells[0] : Vector2Int.zero;
            }
        }

        static int FindNearestSeed(Vector2Int cell, Vector2Int[] seeds)
        {
            int bestIndex = -1;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < seeds.Length; i++)
            {
                int distance = HexDistance(cell, seeds[i]);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        static int HexDistance(Vector2Int a, Vector2Int b)
        {
            Vector2Int axialA = OffsetToAxial(a);
            Vector2Int axialB = OffsetToAxial(b);
            int dq = axialA.x - axialB.x;
            int dr = axialA.y - axialB.y;
            int ds = -axialA.x - axialA.y + axialB.x + axialB.y;
            return (Mathf.Abs(dq) + Mathf.Abs(dr) + Mathf.Abs(ds)) / 2;
        }

        static WorldMapRegion CreateMapRegion(string id, string displayName, Team owner, Vector3 position,
            GameObject detailRoot, TerritoryController linkedTerritory, BossSiegeEncounter siege, Transform detailEntryPoint, Transform parent)
        {
            var regionObject = new GameObject("MapRegion_" + id);
            regionObject.transform.SetParent(parent, false);
            regionObject.transform.position = position;
            var region = regionObject.AddComponent<WorldMapRegion>();
            region.regionId = id;
            region.displayName = displayName;
            region.startingOwner = region.owner = owner;
            region.linkedTerritory = linkedTerritory;
            region.siegeEncounter = siege;
            region.detailRoot = detailRoot;
            region.detailEntryPoint = detailEntryPoint;
            return region;
        }

        static GameObject CreateHexLineObject(string name, Transform parent, Vector3 position, float radius, Material material, float width, bool local)
        {
            GameObject lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            if (local)
            {
                lineObject.transform.localPosition = position;
            }
            else
            {
                lineObject.transform.position = position;
            }

            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 6;
            line.widthMultiplier = width;
            line.numCornerVertices = 3;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = material;
            line.startColor = material != null ? material.color : Color.white;
            line.endColor = line.startColor;

            Vector3[] corners = CreateHexCorners(radius);
            for (int i = 0; i < corners.Length; i++)
            {
                line.SetPosition(i, corners[i]);
            }

            return lineObject;
        }

        static Vector3[] CreateHexCorners(float radius)
        {
            Vector3[] corners = new Vector3[6];
            for (int i = 0; i < corners.Length; i++)
            {
                float angle = Mathf.Deg2Rad * (90f - i * 60f);
                corners[i] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            }

            return corners;
        }

        static Mesh CreateHexOverlayMesh(float radius)
        {
            Vector3[] vertices = new Vector3[7];
            vertices[0] = Vector3.zero;
            for (int i = 0; i < 6; i++)
            {
                float angle = Mathf.Deg2Rad * (90f - i * 60f);
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            }

            int[] triangles =
            {
                0, 1, 2,
                0, 2, 3,
                0, 3, 4,
                0, 4, 5,
                0, 5, 6,
                0, 6, 1
            };

            Mesh mesh = new Mesh { name = "ProvinceHexOverlay" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static TerritoryController CreateEnemyTerritory(Vector3 center, ResourceWallet wallet, Transform parent, Material enemy, Material player, Material wood, Material stone)
        {
            GameObject territoryObject = new GameObject("EnemyTerritory_IronGate");
            territoryObject.transform.SetParent(parent, false);
            TerritoryController territory = territoryObject.AddComponent<TerritoryController>();
            territory.displayName = "Iron Gate Citadel";
            territory.playerWallet = wallet;
            territory.captureReward = new[]
            {
                new ResourceAmount(ResourceKind.Gold, 350),
                new ResourceAmount(ResourceKind.Wood, 250),
                new ResourceAmount(ResourceKind.Stone, 250)
            };

            GameObject enemyRoot = new GameObject("EnemyOwnershipVisuals");
            enemyRoot.transform.SetParent(territoryObject.transform, false);
            CreateModel(HexRoot + "building-castle.fbx", "EnemyKeep", enemyRoot.transform, center + new Vector3(0f, 0f, 5f), new Vector3(0f, 180f, 0f), Vector3.one * 3.2f, false);
            CreateModel(HexRoot + "building-walls.fbx", "EnemyWalls_Front", enemyRoot.transform, center + new Vector3(0f, 0f, -2.5f), Vector3.zero, Vector3.one * 2.2f, false);
            CreateModel(HexRoot + "building-wall.fbx", "EnemyWall_Left", enemyRoot.transform, center + new Vector3(-7f, 0f, 2f), new Vector3(0f, 90f, 0f), Vector3.one * 2f, false);
            CreateModel(HexRoot + "building-wall.fbx", "EnemyWall_Right", enemyRoot.transform, center + new Vector3(7f, 0f, 2f), new Vector3(0f, 90f, 0f), Vector3.one * 2f, false);

            GameObject playerRoot = new GameObject("PlayerOwnershipVisuals");
            playerRoot.transform.SetParent(territoryObject.transform, false);
            CreateModel(HexRoot + "building-village.fbx", "CapturedVillage", playerRoot.transform, center + new Vector3(0f, 0f, 5f), new Vector3(0f, 180f, 0f), Vector3.one * 3f, false);

            GameObject expansionRoot = new GameObject("CapturedExpansionSlots");
            expansionRoot.transform.SetParent(territoryObject.transform, false);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * 8f;
                float z = (i < 2 ? -1f : 1f) * 7f;
                GameObject slot = CreateModel(TowerDefenseRoot + "selection-b.fbx", "BuildSlot_" + (i + 1), expansionRoot.transform, center + new Vector3(x, 0.12f, z), Vector3.zero, Vector3.one * 1.6f, false);
                if (slot == null)
                {
                    CreatePrimitive("BuildSlot_" + (i + 1), PrimitiveType.Cylinder, center + new Vector3(x, 0.15f, z), new Vector3(4f, 0.15f, 4f), wood, expansionRoot.transform);
                }
            }

            territory.enemyVisualRoot = enemyRoot;
            territory.playerVisualRoot = playerRoot;
            territory.playerExpansionRoot = expansionRoot;
            playerRoot.SetActive(false);
            expansionRoot.SetActive(false);
            return territory;
        }

        static BossSiegeEncounter CreateSiegeEncounter(Vector3 center, GameObject player, TerritoryController territory, Transform parent, Material barrierMaterial, Material bossMarker)
        {
            GameObject encounterObject = new GameObject("IronGateSiege");
            encounterObject.transform.SetParent(parent, false);
            encounterObject.transform.position = center + new Vector3(0f, 0f, -15f);
            BossSiegeEncounter siege = encounterObject.AddComponent<BossSiegeEncounter>();
            siege.territory = territory;
            siege.requiredArmySize = 3;

            Transform hold = CreateMarker("ArmyHoldPoint", center + new Vector3(0f, 0f, -19f), parent);
            Transform playerStart = CreateMarker("BossPlayerStart", center + new Vector3(0f, 0f, -8f), parent);
            playerStart.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            siege.armyHoldPoint = hold;
            siege.playerStart = playerStart;

            GameObject bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Enemies/BossEnemyPrototype.prefab");
            GameObject bossObject;
            if (bossPrefab != null)
            {
                bossObject = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab);
                bossObject.transform.SetParent(parent, true);
                bossObject.transform.SetPositionAndRotation(center + new Vector3(0f, 0f, 6f), Quaternion.Euler(0f, 180f, 0f));
                bossObject.name = "IronGateBoss";
                BossEnemyAI bossAI = bossObject.GetComponent<BossEnemyAI>();
                if (bossAI != null)
                {
                    bossAI.bossTitle = "General Arashi, Warden of the Iron Gate";
                    bossAI.target = player != null ? player.transform : null;
                }
            }
            else
            {
                bossObject = CreatePrimitive("IronGateBoss", PrimitiveType.Capsule, center + new Vector3(0f, 1f, 6f), new Vector3(1.5f, 2f, 1.5f), bossMarker, parent);
                bossObject.AddComponent<CharacterController>();
                bossObject.AddComponent<HealthComponent>().maxHealth = 300f;
                bossObject.AddComponent<PostureComponent>().maxPosture = 180f;
                Combatant fallbackCombatant = bossObject.AddComponent<Combatant>();
                fallbackCombatant.team = Team.Enemy;
                fallbackCombatant.deathOnPostureBreak = true;
            }

            siege.bossRoot = bossObject;
            siege.boss = bossObject.GetComponent<Combatant>();
            bossObject.SetActive(false);

            GameObject leftBarrier = CreatePrimitive("BossBarrier_Left", PrimitiveType.Cube, center + new Vector3(-9f, 2f, 0f), new Vector3(1f, 4f, 24f), barrierMaterial, parent);
            GameObject rightBarrier = CreatePrimitive("BossBarrier_Right", PrimitiveType.Cube, center + new Vector3(9f, 2f, 0f), new Vector3(1f, 4f, 24f), barrierMaterial, parent);
            GameObject gateBarrier = CreatePrimitive("BossBarrier_Gate", PrimitiveType.Cube, center + new Vector3(0f, 2f, -11f), new Vector3(18f, 4f, 1f), barrierMaterial, parent);
            siege.arenaBarriers = new[] { leftBarrier.GetComponent<Collider>(), rightBarrier.GetComponent<Collider>(), gateBarrier.GetComponent<Collider>() };
            siege.arenaBarrierRenderers = new[] { leftBarrier.GetComponent<Renderer>(), rightBarrier.GetComponent<Renderer>(), gateBarrier.GetComponent<Renderer>() };
            return siege;
        }

        static RaidSpawner CreateRaidSpawner(Vector3 position, Vector3 targetPosition, PrefabPool pool, Transform parent)
        {
            GameObject spawnerObject = new GameObject("EnemyRaidSpawner");
            spawnerObject.transform.SetParent(parent, false);
            spawnerObject.transform.position = position;
            Transform target = CreateMarker("RaidAttackTarget", targetPosition, parent);
            RaidSpawner spawner = spawnerObject.AddComponent<RaidSpawner>();
            spawner.unitPool = pool;
            spawner.attackTarget = target;
            return spawner;
        }

        static BuildingController CreateBuildingInstance(GameObject prefab, string name, Vector3 position, ResourceWallet wallet, Transform parent)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.SetParent(parent, true);
            instance.transform.position = position;
            BuildingController building = instance.GetComponent<BuildingController>();
            building.wallet = wallet;
            ResourceProducer producer = instance.GetComponent<ResourceProducer>();
            if (producer != null)
            {
                producer.wallet = wallet;
                producer.building = building;
            }

            BarracksTrainer trainer = instance.GetComponent<BarracksTrainer>();
            if (trainer != null)
            {
                trainer.wallet = wallet;
                trainer.building = building;
            }

            return building;
        }

        internal static void AddCombatEffects(GameObject systems)
        {
            EnsureFolders();
            GameObject hitVfx = CreateParticlePrefab("VFX_Hit", new Color(0.9f, 0.08f, 0.04f), 18, 6f, 0.12f, 0.45f);
            GameObject blockVfx = CreateParticlePrefab("VFX_Block", new Color(1f, 0.42f, 0.06f), 20, 5f, 0.09f, 0.35f);
            GameObject deflectVfx = CreateParticlePrefab("VFX_Deflect", new Color(0.12f, 0.72f, 1f), 28, 7f, 0.08f, 0.42f);
            GameObject parryVfx = CreateParticlePrefab("VFX_Parry", new Color(1f, 0.82f, 0.16f), 42, 9f, 0.11f, 0.55f);
            GameObject killVfx = CreateParticlePrefab("VFX_Deathblow", new Color(0.72f, 0.02f, 0.04f), 54, 10f, 0.14f, 0.75f);
            CreateCombatVfxService(systems, hitVfx, blockVfx, deflectVfx, parryVfx, killVfx);
        }

        static void CreateCombatVfxService(GameObject systems, GameObject hit, GameObject block, GameObject deflect, GameObject parry, GameObject kill)
        {
            CombatVfxService service = systems.AddComponent<CombatVfxService>();
            service.hitPool = AddPool(systems, "HitVfxPool", hit, 10, false);
            service.blockedPool = AddPool(systems, "BlockVfxPool", block, 8, false);
            service.deflectPool = AddPool(systems, "DeflectVfxPool", deflect, 10, false);
            service.parryPool = AddPool(systems, "ParryVfxPool", parry, 8, false);
            service.killPool = AddPool(systems, "KillVfxPool", kill, 4, false);
        }

        static PrefabPool AddPool(GameObject owner, string poolName, GameObject prefab, int size, bool allowGrowth)
        {
            PrefabPool pool = owner.AddComponent<PrefabPool>();
            pool.prefab = prefab;
            pool.initialSize = size;
            pool.allowGrowth = allowGrowth;
            return pool;
        }

        static GameObject CreateSoldierPrefab(string prefabName, string heroPrefabPath, string controllerAssetPath,
            string rightWeaponPath, string leftWeaponPath, Material fallbackMaterial)
        {
            string path = PrefabRoot + "/" + prefabName + ".prefab";
            GameObject root = new GameObject(prefabName);
            CharacterController controller = root.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.45f;
            controller.minMoveDistance = 0f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            root.AddComponent<HealthComponent>().maxHealth = 75f;
            PostureComponent posture = root.AddComponent<PostureComponent>();
            posture.maxPosture = 50f;
            Combatant combatant = root.AddComponent<Combatant>();
            combatant.team = Team.Player;
            combatant.deathOnPostureBreak = false;
            root.AddComponent<Hurtbox>().owner = combatant;

            GameObject visualRoot = new GameObject("SoldierVisual");
            visualRoot.transform.SetParent(root.transform, false);
            visualRoot.transform.localPosition = Vector3.up * 0.48f;
            Material heroMaterial = GetHeroDefaultMaterial();
            GameObject hero = CreateModel(heroPrefabPath, "HeroModel", visualRoot.transform, Vector3.zero, Vector3.zero, Vector3.one * 1.82f, true);
            if (hero != null)
            {
                ApplyMaterialRecursive(hero, heroMaterial);
                Animator animator = hero.GetComponentInChildren<Animator>();
                if (animator == null)
                {
                    animator = hero.AddComponent<Animator>();
                }

                RuntimeAnimatorController animCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerAssetPath);
                if (animCtrl != null)
                {
                    animator.runtimeAnimatorController = animCtrl;
                }

                Avatar sharedAvatar = LoadHeroAvatar();
                if (sharedAvatar != null)
                {
                    animator.avatar = sharedAvatar;
                }

                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                CharacterAnimatorBridge bridge = root.AddComponent<CharacterAnimatorBridge>();
                bridge.animator = animator;
                bridge.characterController = controller;
                bridge.combatant = combatant;

                AttachSocketWeapon(hero.transform, visualRoot.transform, "weapon_r", rightWeaponPath, "RightWeapon", heroMaterial, new Vector3(0.42f, 1.05f, 0.52f));
                AttachSocketWeapon(hero.transform, visualRoot.transform, "weapon_l", leftWeaponPath, "LeftWeapon", heroMaterial, new Vector3(-0.42f, 1.05f, 0.52f));
                HeroAppearanceBuilder.Prepare(animator);
            }
            else
            {
                GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                visual.name = "FallbackSoldierCapsule";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = Vector3.up * 0.9f;
                UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
                ApplyMaterial(visual, fallbackMaterial);
            }

            root.AddComponent<ArmyUnitAI>();
            GameObject prefab = SavePrefab(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static Avatar LoadHeroAvatar()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("Assets/Model3D/Heroes/Animation/SwordAndShield/Idle_Battle_SwordAndShiled.fbx");
            foreach (UnityEngine.Object asset in assets)
            {
                if (asset is Avatar avatar)
                {
                    return avatar;
                }
            }

            return null;
        }

        static void AttachSocketWeapon(Transform modelRoot, Transform fallbackParent, string socketName, string weaponPath, string name, Material material, Vector3 fallbackPos)
        {
            if (string.IsNullOrEmpty(weaponPath))
            {
                return;
            }

            GameObject weapon = CreateModel(weaponPath, name, fallbackParent, fallbackPos, Vector3.zero, Vector3.one, true);
            if (weapon == null)
            {
                return;
            }

            Transform socket = FindDeepTransform(modelRoot, socketName);
            if (socket != null)
            {
                weapon.transform.SetParent(socket, false);
                weapon.transform.localPosition = Vector3.zero;
                weapon.transform.localRotation = Quaternion.identity;
                weapon.transform.localScale = Vector3.one;
            }

            ApplyMaterialRecursive(weapon, material);
        }

        static Transform FindDeepTransform(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform match = FindDeepTransform(root.GetChild(i), targetName);
                if (match != null) return match;
            }

            return null;
        }

        static GameObject CreateProjectilePrefab(Material material)
        {
            GameObject projectile = new GameObject("DefenseProjectile");
            projectile.name = "DefenseProjectile";
            GameObject visual = CreateModel(TowerDefenseRoot + "weapon-ammo-arrow.fbx", "ArrowVisual", projectile.transform, Vector3.zero, new Vector3(0f, 90f, 0f), Vector3.one * 1.35f, true);
            if (visual == null)
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                visual.name = "FallbackSphere";
                visual.transform.SetParent(projectile.transform, false);
                visual.transform.localScale = Vector3.one * 0.22f;
                UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
                ApplyMaterial(visual, material);
            }

            projectile.AddComponent<DefenseProjectile>();
            GameObject prefab = SavePrefab(projectile, PrefabRoot + "/DefenseProjectile.prefab");
            UnityEngine.Object.DestroyImmediate(projectile);
            return prefab;
        }

        static GameObject CreateParticlePrefab(string name, Color color, int burstCount, float speed, float size, float lifetime)
        {
            GameObject effect = new GameObject(name);
            ParticleSystem particle = effect.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particle.main;
            main.loop = false;
            main.playOnAwake = true;
            main.duration = 0.2f;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(64, burstCount * 2);
            ParticleSystem.EmissionModule emission = particle.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstCount) });
            ParticleSystem.ShapeModule shape = particle.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = name.Contains("Parry") ? 75f : 28f;
            shape.radius = name.Contains("Parry") ? 0.45f : 0.12f;
            ParticleSystem.ColorOverLifetimeModule colorLife = particle.colorOverLifetime;
            colorLife.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(Color.white, 0.35f), new GradientColorKey(color * 0.5f, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colorLife.color = gradient;
            ParticleSystemRenderer renderer = effect.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.8f;
            renderer.material = CreateParticleMaterial(name + "_Material", color);
            PooledParticleEffect pooled = effect.AddComponent<PooledParticleEffect>();
            pooled.returnDelay = lifetime + 0.35f;

            GameObject prefab = SavePrefab(effect, VfxRoot + "/" + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(effect);
            return prefab;
        }

        static GameObject CreateBuildingPrefab(string name, BuildingKind kind, BuildingDefinition definition, Material primary, Material secondary, Material accent)
        {
            GameObject root = new GameObject(name);
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 1.5f, 0f);
            collider.size = new Vector3(5f, 3f, 5f);
            root.AddComponent<HealthComponent>().maxHealth = 250f;
            PostureComponent posture = root.AddComponent<PostureComponent>();
            posture.maxPosture = 500f;
            Combatant combatant = root.AddComponent<Combatant>();
            combatant.team = Team.Player;
            combatant.deathOnPostureBreak = false;
            combatant.defendedPushbackChance = 0f;
            root.AddComponent<Hurtbox>().owner = combatant;
            BuildingController building = root.AddComponent<BuildingController>();
            building.definition = definition;
            building.levelVisuals = new GameObject[3];

            for (int level = 0; level < 3; level++)
            {
                GameObject visualRoot = new GameObject("Level_" + (level + 1));
                visualRoot.transform.SetParent(root.transform, false);
                visualRoot.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                if (!CreatePolishedBuildingLevel(kind, level, visualRoot.transform))
                {
                    float width = 4.5f + level * 0.9f;
                    float height = 2.4f + level * 0.85f;
                    CreatePrimitive("Main", PrimitiveType.Cube, new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, width * 0.85f), primary, visualRoot.transform, true);
                    CreatePrimitive("Roof", PrimitiveType.Cube, new Vector3(0f, height + 0.35f, 0f), new Vector3(width + 0.7f, 0.45f, width + 0.4f), secondary, visualRoot.transform, true);
                    for (int detail = 0; detail <= level; detail++)
                    {
                        float x = (detail - level * 0.5f) * 1.4f;
                        CreatePrimitive("Accent_" + detail, PrimitiveType.Cylinder, new Vector3(x, height + 1f, 0f), new Vector3(0.25f, 0.8f, 0.25f), accent, visualRoot.transform, true);
                    }
                }

                building.levelVisuals[level] = visualRoot;
                visualRoot.SetActive(level == 0);
            }

            if (kind == BuildingKind.TownHall || kind == BuildingKind.Farm || kind == BuildingKind.LumberMill || kind == BuildingKind.Quarry)
            {
                root.AddComponent<ResourceProducer>().building = building;
            }
            else if (kind == BuildingKind.Barracks)
            {
                BarracksTrainer trainer = root.AddComponent<BarracksTrainer>();
                trainer.building = building;
                trainer.spawnPoint = CreateMarker("SpawnPoint", new Vector3(0f, 0f, 4f), root.transform, true);
            }
            else if (kind == BuildingKind.GuardTower)
            {
                DefenseTower tower = root.AddComponent<DefenseTower>();
                tower.building = building;
                tower.muzzle = CreateMarker("Muzzle", new Vector3(0f, 5.2f, 0f), root.transform, true);
            }

            GameObject prefab = SavePrefab(root, PrefabRoot + "/" + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static bool CreatePolishedBuildingLevel(BuildingKind kind, int level, Transform parent)
        {
            CreateModel(TowerDefenseRoot + "spawn-square.fbx", "Foundation", parent, Vector3.zero, Vector3.zero, Vector3.one * (1.15f + level * 0.18f), true);
            switch (kind)
            {
                case BuildingKind.TownHall:
                    return CreateTownHallVisual(level, parent);
                case BuildingKind.Farm:
                    return CreateFarmVisual(level, parent);
                case BuildingKind.LumberMill:
                    return CreateLumberMillVisual(level, parent);
                case BuildingKind.Quarry:
                    return CreateQuarryVisual(level, parent);
                case BuildingKind.Barracks:
                    return CreateBarracksVisual(level, parent);
                case BuildingKind.GuardTower:
                    return CreateGuardTowerVisual(level, parent);
                case BuildingKind.Wall:
                    return CreateWallVisual(level, parent);
                default:
                    return false;
            }
        }

        static bool CreateTownHallVisual(int level, Transform parent)
        {
            string main = level == 0 ? "building-village.fbx" : level == 1 ? "building-market.fbx" : "building-castle.fbx";
            GameObject created = CreateModel(HexRoot + main, "TownHallModel", parent, Vector3.zero, Vector3.zero, Vector3.one * (1.9f + level * 0.45f), true);
            if (created == null)
            {
                return false;
            }

            if (level >= 1)
            {
                CreateModel(HexRoot + "building-house.fbx", "HouseDetail_A", parent, new Vector3(-2.6f, 0f, -1.8f), new Vector3(0f, -25f, 0f), Vector3.one * 1.1f, true);
                CreateModel(HexRoot + "unit-tree.fbx", "TreeDetail_A", parent, new Vector3(2.9f, 0f, -2.1f), Vector3.zero, Vector3.one * 1.15f, true);
            }

            if (level >= 2)
            {
                CreateModel(HexRoot + "building-walls.fbx", "TownWallDetail", parent, new Vector3(0f, 0f, 1.7f), Vector3.zero, Vector3.one * 1.8f, true);
            }

            return true;
        }

        static bool CreateFarmVisual(int level, Transform parent)
        {
            GameObject created = CreateModel(HexRoot + "building-farm.fbx", "FarmModel", parent, Vector3.zero, Vector3.zero, Vector3.one * (1.75f + level * 0.25f), true);
            if (created == null)
            {
                return false;
            }

            if (level >= 1)
            {
                CreateModel(HexRoot + "building-mill.fbx", "MillDetail", parent, new Vector3(2.8f, 0f, 0.6f), new Vector3(0f, -18f, 0f), Vector3.one * 1.25f, true);
                CreateModel(HexRoot + "building-sheep.fbx", "SheepPen", parent, new Vector3(-2.6f, 0f, -1.2f), new Vector3(0f, 28f, 0f), Vector3.one * 1.05f, true);
            }

            if (level >= 2)
            {
                CreateModel(HexRoot + "building-watermill.fbx", "WaterMillDetail", parent, new Vector3(-2.4f, 0f, 2.2f), new Vector3(0f, 35f, 0f), Vector3.one * 1.1f, true);
            }

            return true;
        }

        static bool CreateBarracksVisual(int level, Transform parent)
        {
            string main = level == 0 ? "building-cabin.fbx" : "building-archery.fbx";
            GameObject created = CreateModel(HexRoot + main, "BarracksModel", parent, Vector3.zero, new Vector3(0f, 180f, 0f), Vector3.one * (1.9f + level * 0.3f), true);
            if (created == null)
            {
                return false;
            }

            CreateModel(HexRoot + "building-wall.fbx", "TrainingWall_A", parent, new Vector3(-2.8f, 0f, 1.6f), new Vector3(0f, 90f, 0f), Vector3.one * (1f + level * 0.16f), true);
            CreateModel(HexRoot + "building-wall.fbx", "TrainingWall_B", parent, new Vector3(2.8f, 0f, 1.6f), new Vector3(0f, 90f, 0f), Vector3.one * (1f + level * 0.16f), true);
            if (level >= 2)
            {
                CreateModel(TowerDefenseRoot + "wood-structure-high.fbx", "WatchPlatform", parent, new Vector3(0f, 0f, -2.2f), Vector3.zero, Vector3.one * 1.15f, true);
            }

            return true;
        }

        static bool CreateGuardTowerVisual(int level, Transform parent)
        {
            string bottom = level == 0 ? "tower-round-bottom-a.fbx" : level == 1 ? "tower-round-bottom-b.fbx" : "tower-round-bottom-c.fbx";
            string middle = level == 0 ? "tower-round-middle-a.fbx" : level == 1 ? "tower-round-middle-b.fbx" : "tower-round-middle-c.fbx";
            string top = level == 0 ? "tower-round-top-a.fbx" : level == 1 ? "tower-round-top-b.fbx" : "tower-round-top-c.fbx";
            float towerScale = 2.18f + level * 0.2f;
            float heightMultiplier = towerScale / 1.45f;
            GameObject created = CreateModel(TowerDefenseRoot + bottom, "TowerBottom", parent, Vector3.zero, Vector3.zero, Vector3.one * towerScale, true);
            if (created == null)
            {
                return false;
            }

            CreateModel(TowerDefenseRoot + middle, "TowerMiddle", parent, new Vector3(0f, 1.25f * heightMultiplier, 0f), Vector3.zero, Vector3.one * towerScale, true);
            CreateModel(TowerDefenseRoot + top, "TowerTop", parent, new Vector3(0f, (2.7f + level * 0.25f) * heightMultiplier, 0f), Vector3.zero, Vector3.one * towerScale, true);
            string weapon = level == 0 ? "weapon-ballista.fbx" : level == 1 ? "weapon-catapult.fbx" : "weapon-cannon.fbx";
            CreateModel(TowerDefenseRoot + weapon, "TowerWeapon", parent, new Vector3(0f, (4.55f + level * 0.35f) * heightMultiplier, 0.15f), Vector3.zero, Vector3.one * (1.55f + level * 0.12f), true);
            if (level >= 2)
            {
                CreateModel(TowerDefenseRoot + "tower-round-crystals.fbx", "CrystalAmplifier", parent, new Vector3(0f, 3.6f * heightMultiplier, 0f), Vector3.zero, Vector3.one * 1.72f, true);
            }

            return true;
        }

        static bool CreateLumberMillVisual(int level, Transform parent)
        {
            GameObject created = CreateModel(HexRoot + "building-mill.fbx", "LumberMillModel", parent, Vector3.zero, Vector3.zero, Vector3.one * (1.7f + level * 0.25f), true);
            if (created == null) return false;
            CreateModel(HexRoot + "unit-tree.fbx", "LumberTree_A", parent, new Vector3(-2.3f, 0f, -1.6f), Vector3.zero, Vector3.one * 1.15f, true);
            if (level >= 1)
            {
                CreateModel(HexRoot + "building-cabin.fbx", "LumberCabin", parent, new Vector3(2.2f, 0f, 1.2f), Vector3.zero, Vector3.one * 1.1f, true);
            }

            if (level >= 2)
            {
                CreateModel(HexRoot + "building-watermill.fbx", "LumberWaterMill", parent, new Vector3(-2.1f, 0f, 2f), Vector3.zero, Vector3.one * 1.15f, true);
            }

            return true;
        }

        static bool CreateQuarryVisual(int level, Transform parent)
        {
            string main = level >= 1 ? "building-smelter.fbx" : "building-mine.fbx";
            GameObject created = CreateModel(HexRoot + main, "QuarryModel", parent, Vector3.zero, Vector3.zero, Vector3.one * (1.75f + level * 0.25f), true);
            if (created == null) return false;
            CreateModel(HexRoot + "stone-rocks.fbx", "QuarryRocks", parent, new Vector3(-2.2f, 0f, -1.5f), Vector3.zero, Vector3.one * 1.2f, true);
            if (level >= 2)
            {
                CreateModel(HexRoot + "building-mine.fbx", "QuarryShaft", parent, new Vector3(2.3f, 0f, 1.4f), new Vector3(0f, 45f, 0f), Vector3.one * 1.15f, true);
            }

            return true;
        }

        static bool CreateWallVisual(int level, Transform parent)
        {
            string main = level >= 1 ? "building-walls.fbx" : "building-wall.fbx";
            GameObject created = CreateModel(HexRoot + main, "WallMain", parent, Vector3.zero, Vector3.zero, Vector3.one * (2.1f + level * 0.2f), true);
            if (created == null) return false;
            if (level >= 1)
            {
                CreateModel(HexRoot + "unit-wall-tower.fbx", "WallBastion_L", parent, new Vector3(-2f, 0f, 0f), Vector3.zero, Vector3.one * 1.5f, true);
                CreateModel(HexRoot + "unit-wall-tower.fbx", "WallBastion_R", parent, new Vector3(2f, 0f, 0f), Vector3.zero, Vector3.one * 1.5f, true);
            }

            return true;
        }

        static UnitDefinition CreateAshigaruDefinition(GameObject prefab)
        {
            UnitDefinition definition = LoadOrCreateAsset<UnitDefinition>(StrategyRoot + "/Units/UNIT_Ashigaru.asset");
            definition.unitId = "ashigaru";
            definition.displayName = "Kiếm Khiên";
            definition.shortLabel = "Kiếm";
            definition.role = UnitRole.Infantry;
            definition.prefab = prefab;
            definition.trainingDuration = 4f;
            definition.trainingCost = new[] { new ResourceAmount(ResourceKind.Food, 45), new ResourceAmount(ResourceKind.Gold, 25) };
            definition.maxHealth = 85f;
            definition.moveSpeed = 3.8f;
            definition.attackDamage = 11f;
            definition.postureDamage = 14f;
            definition.attackRange = 1.9f;
            definition.attackCooldown = 1.0f;
            definition.windupTime = 0.24f;
            definition.detectionRange = 10f;
            definition.populationCost = 1;
            definition.isRanged = false;
            definition.blockChance = 0.28f;
            definition.structureDamageMultiplier = 1f;
            EditorUtility.SetDirty(definition);
            return definition;
        }

        static UnitDefinition CreateYariDefinition(GameObject prefab)
        {
            UnitDefinition definition = LoadOrCreateAsset<UnitDefinition>(StrategyRoot + "/Units/UNIT_Yari.asset");
            definition.unitId = "yari";
            definition.displayName = "Thương Binh";
            definition.shortLabel = "Thương";
            definition.role = UnitRole.Spearman;
            definition.prefab = prefab;
            definition.trainingDuration = 4.5f;
            definition.trainingCost = new[] { new ResourceAmount(ResourceKind.Food, 55), new ResourceAmount(ResourceKind.Gold, 35), new ResourceAmount(ResourceKind.Wood, 15) };
            definition.maxHealth = 72f;
            definition.moveSpeed = 4.5f;
            definition.attackDamage = 15f;
            definition.postureDamage = 18f;
            definition.attackRange = 2.5f;
            definition.attackCooldown = 1.05f;
            definition.windupTime = 0.22f;
            definition.detectionRange = 11f;
            definition.populationCost = 1;
            definition.isRanged = false;
            definition.blockChance = 0.1f;
            definition.structureDamageMultiplier = 1.4f;
            EditorUtility.SetDirty(definition);
            return definition;
        }

        static UnitDefinition CreateYumiDefinition(GameObject prefab)
        {
            UnitDefinition definition = LoadOrCreateAsset<UnitDefinition>(StrategyRoot + "/Units/UNIT_Yumi.asset");
            definition.unitId = "yumi";
            definition.displayName = "Cung Thủ";
            definition.shortLabel = "Cung";
            definition.role = UnitRole.Archer;
            definition.prefab = prefab;
            definition.trainingDuration = 4.5f;
            definition.trainingCost = new[] { new ResourceAmount(ResourceKind.Food, 40), new ResourceAmount(ResourceKind.Gold, 35), new ResourceAmount(ResourceKind.Wood, 30) };
            definition.maxHealth = 54f;
            definition.moveSpeed = 3.7f;
            definition.attackDamage = 12f;
            definition.postureDamage = 8f;
            definition.attackRange = 11.5f;
            definition.attackCooldown = 1.25f;
            definition.windupTime = 0.28f;
            definition.detectionRange = 13f;
            definition.populationCost = 1;
            definition.isRanged = true;
            definition.projectileSpeed = 22f;
            definition.blockChance = 0f;
            definition.structureDamageMultiplier = 0.85f;
            EditorUtility.SetDirty(definition);
            return definition;
        }

        static BuildingDefinition CreateTownHallDefinition()
        {
            return ConfigureBuilding("BLD_TownHall", "town_hall", "Town Hall", BuildingKind.TownHall, new[]
            {
                Level("Hall I", 350f, null, Income(ResourceKind.Gold, 18, ResourceKind.Wood, 8), 1f, 0f, 0f, 1f, 6),
                Level("Hall II", 520f, Cost(180, 160, 0, 100), Income(ResourceKind.Gold, 30, ResourceKind.Wood, 14), 1.15f, 0f, 0f, 1f, 10, 7f),
                Level("Hall III", 760f, Cost(320, 280, 120, 220), Income(ResourceKind.Gold, 48, ResourceKind.Wood, 24), 1.3f, 0f, 0f, 1f, 16, 10f)
            });
        }

        static BuildingDefinition CreateFarmDefinition()
        {
            return ConfigureBuilding("BLD_Farm", "farm", "Rice Farm", BuildingKind.Farm, new[]
            {
                Level("Farm I", 180f, null, Income(ResourceKind.Food, 42, ResourceKind.Gold, 4), 1f, 0f, 0f, 1f, 2),
                Level("Farm II", 280f, Cost(80, 120, 0, 30), Income(ResourceKind.Food, 72, ResourceKind.Gold, 8), 1f, 0f, 0f, 1f, 4, 5f),
                Level("Farm III", 420f, Cost(160, 220, 0, 80), Income(ResourceKind.Food, 115, ResourceKind.Gold, 12), 1f, 0f, 0f, 1f, 7, 8f)
            });
        }

        static BuildingDefinition CreateBarracksDefinition()
        {
            return ConfigureBuilding("BLD_Barracks", "barracks", "Ashigaru Barracks", BuildingKind.Barracks, new[]
            {
                Level("Barracks I", 300f, null, null, 1f, 0f, 0f, 1f, 0),
                Level("Barracks II", 460f, Cost(140, 180, 60, 80), null, 1.35f, 0f, 0f, 1f, 0, 7f),
                Level("Barracks III", 650f, Cost(260, 300, 120, 160), null, 1.75f, 0f, 0f, 1f, 0, 10f)
            });
        }

        static BuildingDefinition CreateTowerDefinition()
        {
            return ConfigureBuilding("BLD_GuardTower", "guard_tower", "Guard Tower", BuildingKind.GuardTower, new[]
            {
                Level("Tower I", 260f, null, null, 1f, 14f, 14f, 1.2f, 0),
                Level("Tower II", 410f, Cost(100, 160, 0, 120), null, 1f, 22f, 17f, 0.95f, 0, 6f),
                Level("Tower III", 620f, Cost(220, 260, 0, 220), null, 1f, 34f, 20f, 0.72f, 0, 9f)
            });
        }

        static BuildingDefinition CreateLumberMillDefinition()
        {
            return ConfigureBuilding("BLD_LumberMill", "lumber_mill", "Lumber Mill", BuildingKind.LumberMill, new[]
            {
                Level("Lumber I", 200f, null, Income(ResourceKind.Wood, 48, ResourceKind.Gold, 6), 1f, 0f, 0f, 1f, 0),
                Level("Lumber II", 310f, Cost(70, 90, 0, 60), Income(ResourceKind.Wood, 84, ResourceKind.Gold, 10), 1f, 0f, 0f, 1f, 0, 5f),
                Level("Lumber III", 450f, Cost(140, 160, 0, 120), Income(ResourceKind.Wood, 130, ResourceKind.Gold, 16), 1f, 0f, 0f, 1f, 0, 8f)
            });
        }

        static BuildingDefinition CreateQuarryDefinition()
        {
            return ConfigureBuilding("BLD_Quarry", "quarry", "Stone Quarry", BuildingKind.Quarry, new[]
            {
                Level("Quarry I", 240f, null, Income(ResourceKind.Stone, 42, ResourceKind.Gold, 8), 1f, 0f, 0f, 1f, 0),
                Level("Quarry II", 380f, Cost(90, 120, 0, 40), Income(ResourceKind.Stone, 76, ResourceKind.Gold, 14), 1f, 0f, 0f, 1f, 0, 5f),
                Level("Quarry III", 540f, Cost(180, 200, 0, 90), Income(ResourceKind.Stone, 118, ResourceKind.Gold, 22), 1f, 0f, 0f, 1f, 0, 8f)
            });
        }

        static BuildingDefinition CreateWallDefinition()
        {
            return ConfigureBuilding("BLD_Wall", "wall", "Stone Wall", BuildingKind.Wall, new[]
            {
                Level("Wall I", 520f, null, null, 1f, 0f, 0f, 1f, 0),
                Level("Wall II", 850f, Cost(40, 80, 0, 110), null, 1f, 0f, 0f, 1f, 0, 4f),
                Level("Wall III", 1300f, Cost(80, 120, 0, 200), null, 1f, 0f, 0f, 1f, 0, 6f)
            });
        }

        static BuildingDefinition ConfigureBuilding(string assetName, string id, string displayName, BuildingKind kind, BuildingLevelDefinition[] levels)
        {
            BuildingDefinition definition = LoadOrCreateAsset<BuildingDefinition>(StrategyRoot + "/Buildings/" + assetName + ".asset");
            definition.buildingId = id;
            definition.displayName = displayName;
            definition.kind = kind;
            definition.levels = levels;
            EditorUtility.SetDirty(definition);
            return definition;
        }

        static BuildingLevelDefinition Level(string name, float health, ResourceAmount[] cost, ResourceAmount[] income, float trainingSpeed, float towerDamage, float towerRange, float towerCooldown, int population, float upgradeDuration = 0f)
        {
            return new BuildingLevelDefinition
            {
                displayName = name,
                maxHealth = health,
                upgradeCost = cost ?? Array.Empty<ResourceAmount>(),
                productionPerMinute = income ?? Array.Empty<ResourceAmount>(),
                trainingSpeedMultiplier = trainingSpeed,
                towerDamage = towerDamage,
                towerRange = towerRange,
                towerCooldown = towerCooldown,
                populationBonus = population,
                upgradeDuration = upgradeDuration
            };
        }

        static ResourceAmount[] Cost(int gold, int wood, int food, int stone)
        {
            return new[]
            {
                new ResourceAmount(ResourceKind.Gold, gold),
                new ResourceAmount(ResourceKind.Wood, wood),
                new ResourceAmount(ResourceKind.Food, food),
                new ResourceAmount(ResourceKind.Stone, stone)
            };
        }

        static ResourceAmount[] Income(ResourceKind firstKind, int firstAmount, ResourceKind secondKind, int secondAmount)
        {
            return new[] { new ResourceAmount(firstKind, firstAmount), new ResourceAmount(secondKind, secondAmount) };
        }

        static T LoadOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            // A previous build made before the ScriptableObject had its own matching file can leave a missing-script asset.
            if (AssetDatabase.LoadMainAssetAtPath(path) != null || File.Exists(path))
            {
                AssetDatabase.DeleteAsset(path);
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static GameObject SavePrefab(GameObject root, string path)
        {
            // Overwrite in place so other scenes retain the asset GUID and local file IDs.
            return PrefabUtility.SaveAsPrefabAsset(root, path);
        }

        static Transform CreateMarker(string name, Vector3 position, Transform parent, bool local = false)
        {
            GameObject marker = new GameObject(name);
            marker.transform.SetParent(parent, false);
            if (local)
            {
                marker.transform.localPosition = position;
            }
            else
            {
                marker.transform.position = position;
            }

            return marker.transform;
        }

        static GameObject CreatePrimitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Transform parent, bool local = false)
        {
            GameObject primitive = GameObject.CreatePrimitive(type);
            primitive.name = name;
            primitive.transform.SetParent(parent, false);
            if (local)
            {
                primitive.transform.localPosition = position;
            }
            else
            {
                primitive.transform.position = position;
            }

            primitive.transform.localScale = scale;
            ApplyMaterial(primitive, material);
            return primitive;
        }

        static GameObject CreateModel(string assetPath, string name, Transform parent, Vector3 position, Vector3 eulerAngles, Vector3 scale, bool local)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (source == null)
            {
                return null;
            }

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source);
            if (model == null)
            {
                return null;
            }

            model.name = name;
            model.transform.SetParent(parent, false);
            if (local)
            {
                model.transform.localPosition = position;
                model.transform.localRotation = Quaternion.Euler(eulerAngles);
            }
            else
            {
                model.transform.position = position;
                model.transform.rotation = Quaternion.Euler(eulerAngles);
            }

            model.transform.localScale = scale;
            RemoveColliders(model);
            Material atlas = assetPath.StartsWith(HexRoot, StringComparison.Ordinal) ? GetHexAtlasMaterial()
                : assetPath.StartsWith(TowerDefenseRoot, StringComparison.Ordinal) ? GetTowerDefenseAtlasMaterial()
                : null;
            if (atlas != null)
            {
                ApplyMaterialRecursive(model, atlas);
            }

            return model;
        }

        static void RemoveColliders(GameObject root)
        {
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            {
                UnityEngine.Object.DestroyImmediate(collider);
            }
        }

        static void ApplyMaterialRecursive(GameObject target, Material material)
        {
            foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterial = material;
            }
        }

        static Material GetHexAtlasMaterial()
        {
            if (hexAtlasMaterial == null)
            {
                hexAtlasMaterial = CreateAtlasMaterial("MAT_HexagonKit_Atlas", HexColormap);
            }

            return hexAtlasMaterial;
        }

        static Material GetTowerDefenseAtlasMaterial()
        {
            if (towerDefenseAtlasMaterial == null)
            {
                towerDefenseAtlasMaterial = CreateAtlasMaterial("MAT_TowerDefense_Atlas", TowerDefenseColormap);
            }

            return towerDefenseAtlasMaterial;
        }

        static Material GetHeroDefaultMaterial()
        {
            return CreateTexturedMaterial("MAT_Hero_DefaultPBR", HeroAlbedoPath, Color.white);
        }

        static Material CreateAtlasMaterial(string name, string texturePath)
        {
            string materialPath = Root + "/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            else
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture") ?? material.shader;
                material.shader = shader;
            }

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture != null)
            {
                material.mainTexture = texture;
                if (material.HasProperty("_BaseMap"))
                {
                    material.SetTexture("_BaseMap", texture);
                }
            }

            material.color = Color.white;
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHABLEND_ON");
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", Color.white);
            }

            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 0f);
            }

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", 0f);
            }

            if (material.HasProperty("_SpecularHighlights"))
            {
                material.SetFloat("_SpecularHighlights", 0f);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        static Material CreateTexturedMaterial(string name, string texturePath, Color color)
        {
            string materialPath = Root + "/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, materialPath);
            }

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture != null)
            {
                material.mainTexture = texture;
                if (material.HasProperty("_BaseMap"))
                {
                    material.SetTexture("_BaseMap", texture);
                }
            }

            material.color = color;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        static Material CreateTransparentMaterial(string name, Color color, float alpha)
        {
            string path = Root + "/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            color.a = alpha;
            material.color = color;
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
            }

            if (material.HasProperty("_Blend"))
            {
                material.SetFloat("_Blend", 0f);
            }

            if (material.HasProperty("_SrcBlend"))
            {
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            }

            if (material.HasProperty("_DstBlend"))
            {
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }

            if (material.HasProperty("_ZWrite"))
            {
                material.SetFloat("_ZWrite", 0f);
            }

            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHABLEND_ON");
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material CreateMaterial(string name, Color color)
        {
            string path = Root + "/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material CreateLineMaterial(string name, Color color)
        {
            string path = Root + "/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (shader != null)
            {
                material.shader = shader;
            }

            material.color = color;
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Overlay;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", color * 1.7f);
                material.EnableKeyword("_EMISSION");
            }

            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 0f);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        static Material CreateParticleMaterial(string name, Color color)
        {
            string path = Root + "/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Unlit/Color");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        static void ApplyMaterial(GameObject target, Material material)
        {
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        static void ConfigureStrategyRenderSettings()
        {
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.96f, 1f, 0.92f, 1f);
            RenderSettings.subtractiveShadowColor = new Color(0.2f, 0.24f, 0.28f, 1f);
        }

        static void EnsureSceneInBuildSettings(string scenePath)
        {
            if (string.IsNullOrEmpty(scenePath))
            {
                return;
            }

            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (string.Equals(scenes[i].path, scenePath, StringComparison.OrdinalIgnoreCase))
                {
                    scenes[i].enabled = true;
                    EditorBuildSettings.scenes = scenes.ToArray();
                    return;
                }
            }

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void EnsureFolders()
        {
            string[] folders =
            {
                StrategyRoot,
                StrategyRoot + "/Buildings",
                StrategyRoot + "/Units",
                PrefabRoot,
                VfxRoot,
                Root + "/Materials"
            };

            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    Directory.CreateDirectory(folder);
                }
            }

            AssetDatabase.Refresh();
        }

        static void PrepareImportedArtAssets()
        {
            ConfigureCrispTexture(HexColormap);
            ConfigureCrispTexture(TowerDefenseColormap);
        }

        static void ConfigureCrispTexture(string texturePath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            bool changed = false;
            changed |= SetImporterValue(importer.mipmapEnabled, false, value => importer.mipmapEnabled = value);
            changed |= SetImporterValue(importer.sRGBTexture, true, value => importer.sRGBTexture = value);
            changed |= SetImporterValue(importer.filterMode, FilterMode.Point, value => importer.filterMode = value);
            changed |= SetImporterValue(importer.textureCompression, TextureImporterCompression.Uncompressed, value => importer.textureCompression = value);
            changed |= SetImporterValue(importer.alphaIsTransparency, false, value => importer.alphaIsTransparency = value);

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        static bool SetImporterValue<T>(T current, T desired, Action<T> setter)
        {
            if (EqualityComparer<T>.Default.Equals(current, desired))
            {
                return false;
            }

            setter(desired);
            return true;
        }
    }
}
