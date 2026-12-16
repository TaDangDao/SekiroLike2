using System;
using SekiroLike.CameraSystem;
using SekiroLike.Core;
using SekiroLike.Inventory;
using SekiroLike.Strategy;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SekiroLike.Campaign
{
    public enum CampaignMode
    {
        MainMenu,
        WorldMap,
        RegionDetail,
        Combat,
        TrainingGround
    }

    public partial class CampaignGameFlowController : MonoBehaviour
    {
        public string savePrefix = "sekiro_like_campaign";
        public CampaignWorldMapController worldMap;
        public WorldMapRegion[] regions;
        public ResourceWallet wallet;
        public BuildingController[] buildings;
        public BarracksTrainer[] barracks;
        public ArmyDeploymentController deployment;
        public StrategyCommandUI strategyCommandUI;
        public HexBuildingPlacementController buildingPlacement;
        public RegionDetailMapController regionDetailMap;
        public SceneTransitionController sceneTransition;
        public PlayerInventory inventory;
        public Camera mapCamera;
        public Camera regionDetailCamera;
        public StrategyRtsCameraController regionDetailCameraController;
        public Camera gameplayCamera;
        public ThirdPersonCamera thirdPersonCamera;
        public GameObject worldMapRoot;
        public GameObject regionDetailRoot;
        public GameObject combatHudRoot;
        public Transform defaultRegionEntryPoint;
        public MonoBehaviour[] gameplayBehaviours;
        public bool startAtMenu = true;
        public bool loadCombatInSeparateScene = true;
        public string combatSceneName = "SekiroLike_CombatPrototype";
        public string strategySceneName = "SekiroLike_StrategyCampaign";

        CampaignMode mode;
        WorldMapRegion selectedRegion;
        bool inventoryOpen;
        SekiroLike.Environment.DayNightCycle combatLighting;

        public CampaignMode Mode => mode;
        public bool IsCampaignComplete => CountOwnedRegions() >= CountPlayableRegions();

        public string RegionId => selectedRegion != null ? selectedRegion.regionId : CampaignFront.Capital;
        public string RegionName => selectedRegion != null ? selectedRegion.displayName : "Căn cứ";

        void Start()
        {
            // Combat actors share the authored scene but must not fight while the player manages the base.
            foreach (var ai in FindObjectsByType<SekiroLike.AI.BaseEnemyAI>(FindObjectsSortMode.None))
                ai.gameObject.SetActive(false);
            foreach (var boss in FindObjectsByType<SekiroLike.AI.BossEnemyAI>(FindObjectsSortMode.None))
                boss.gameObject.SetActive(false);
            var cycle = FindFirstObjectByType<SekiroLike.Environment.DayNightCycle>();
            if (cycle != null && cycle.enabled) combatLighting = cycle;
            ApplyStrategyViewColors();
            if (worldMap != null)
            {
                worldMap.OnRegionClicked += SelectRegion;
            }

            if (regions != null && regions.Length > 0)
            {
                selectedRegion = regions[0];
            }

            HookTerritoryEvents();
            if (strategyCommandUI && regionDetailMap)
                StartCoroutine(strategyCommandUI.WarmBattlefield(this));
            if (CampaignCombatSceneBridge.Returning)
            {
                var result = CampaignCombatSceneBridge.ConsumeReturn();
                ContinueGame();
                if (result.training) OpenTrainingGround(result.region, result.message, result.retry);
            }
            else if (startAtMenu)
            {
                EnterMainMenu();
            }
            else
            {
                StartNewGame();
            }
        }

        void OnDestroy()
        {
            if (worldMap != null)
            {
                worldMap.OnRegionClicked -= SelectRegion;
            }

            if (regions == null)
            {
                return;
            }

            foreach (WorldMapRegion region in regions)
            {
                if (region != null && region.linkedTerritory != null)
                {
                    region.linkedTerritory.OnCaptured -= HandleTerritoryCaptured;
                }
            }
        }

        public void EnterMainMenu()
        {
            ApplyStrategyViewColors();
            mode = CampaignMode.MainMenu;
            inventoryOpen = false;
            SetWorldMapMode(false);
            SetGameplayMode(false);
            if (strategyCommandUI != null)
            {
                strategyCommandUI.Close();
            }
        }

        public void StartNewGame()
        {
            front = new CampaignFront();
            selectedRegion = FirstRegion();
            PlayerPrefs.DeleteKey(SaveKey("captured"));
            PlayerPrefs.DeleteKey(SaveKey("lastDuel"));
            PlayerPrefs.DeleteKey(SaveKey("duelResult"));
            PlayerPrefs.DeleteKey(SaveKey("battlefield"));
            PlayerPrefs.DeleteKey(SaveKey("battlefield.count"));
            PlayerPrefs.DeleteKey(SaveKey("pendingRegionId"));
            PlayerPrefs.DeleteKey(SaveKey("trainingRegionId"));
            ResetCampaignState();
            SaveCampaign();
            EnterWorldMap();
        }

        public void ContinueGame()
        {
            LoadCampaign();
            RestoreFront();
            EnterWorldMap();
        }

        public void EnterWorldMap()
        {
            ApplyStrategyViewColors();
            mode = CampaignMode.WorldMap;
            inventoryOpen = false;
            SetWorldMapMode(true);
            SetGameplayMode(false);
            if (strategyCommandUI != null)
            {
                strategyCommandUI.Close();
            }

            SelectRegion(selectedRegion != null ? selectedRegion : FirstRegion());
        }

        public void EnterSelectedRegionDetail()
        {
            if (selectedRegion == null || !selectedRegion.IsPlayerOwned)
            {
                return;
            }

            ApplyStrategyViewColors();
            deployed = IsTarget(selectedRegion);
            mode = CampaignMode.RegionDetail;
            regionDetailMap?.ShowRegion(selectedRegion);
            SetWorldMapMode(false);
            SetGameplayMode(true);
            if (strategyCommandUI != null)
            {
                strategyCommandUI.Open(this);
            }

            if (regionDetailCameraController != null)
            {
                regionDetailCameraController.inputEnabled = true;
            }
        }

        public void ChallengeSelectedRegion()
        {
            if (mode == CampaignMode.WorldMap) BeginDuel(selectedRegion, false);
        }

        void BeginDuel(WorldMapRegion region, bool practice)
        {
            if (region == null || sceneTransition == null || sceneTransition.IsRunning) return;
            if (practice ? !front.CanPractice(region.regionId) : !region.HasCombatChallenge) return;
            selectedRegion = region;

            mode = CampaignMode.Combat;
            inventoryOpen = false;
            if (strategyCommandUI != null)
            {
                strategyCommandUI.Close();
            }

            SaveCampaign();
            PlayerPrefs.DeleteKey(SaveKey(practice ? "pendingRegionId" : "trainingRegionId"));
            PlayerPrefs.SetString(SaveKey(practice ? "trainingRegionId" : "pendingRegionId"), region.regionId);
            PlayerPrefs.SetString(SaveKey("strategySceneName"), string.IsNullOrEmpty(strategySceneName) ? SceneManager.GetActiveScene().name : strategySceneName);
            PlayerPrefs.Save();

            // Keep the map camera rendering through the fade until Unity unloads this scene.
            if (worldMap != null) worldMap.interactionEnabled = false;
            sceneTransition.LoadScene(combatSceneName, practice ? "Luyện tập   ·   " + CampaignFront.CommanderName(region.regionId) : "Xuất trận   ·   " + region.displayName);
        }

        void OnGUI()
        {
            switch (mode)
            {
                case CampaignMode.MainMenu:
                    DrawMapBackdrop();
                    DrawMainMenu();
                    break;
                case CampaignMode.WorldMap:
                    DrawWorldMapPanel();
                    break;
                case CampaignMode.TrainingGround:
                    DrawTrainingGround();
                    break;
                case CampaignMode.Combat:
                    if (sceneTransition != null && sceneTransition.IsRunning) DrawMapBackdrop();
                    break;
            }
        }

        public void ReturnFromRegion()
        {
            if (Defending) return;
            SaveCampaign();
            EnterWorldMap();
        }

        void SelectRegion(WorldMapRegion region)
        {
            selectedRegion = region;
        }

        void HookTerritoryEvents()
        {
            if (regions == null)
            {
                return;
            }

            foreach (WorldMapRegion region in regions)
            {
                if (region != null && region.linkedTerritory != null)
                {
                    region.linkedTerritory.OnCaptured -= HandleTerritoryCaptured;
                    region.linkedTerritory.OnCaptured += HandleTerritoryCaptured;
                }
            }
        }

        void HandleTerritoryCaptured(TerritoryController territory)
        {
            if (regions != null)
            {
                foreach (WorldMapRegion region in regions)
                {
                    if (region != null && region.linkedTerritory == territory)
                    {
                        region.SetOwner(territory.owner, false);
                        if (mode != CampaignMode.RegionDetail) selectedRegion = region;
                        break;
                    }
                }
            }

            SaveCampaign();
            if (mode == CampaignMode.Combat)
            {
                EnterWorldMap();
            }
        }

        void ResetCampaignState()
        {
            wallet?.ResetToStartingResources();
            if (regions != null)
            {
                foreach (WorldMapRegion region in regions)
                {
                    if (region == null)
                    {
                        continue;
                    }

                    region.SetOwner(region.regionId == CampaignFront.Capital ? Team.Player : Team.Enemy, true);
                    region.siegeEncounter?.ResetEncounter();
                }
            }

            if (buildings != null)
            {
                foreach (BuildingController building in buildings)
                {
                    building?.SetLevel(0, true);
                }
            }
        }

        void LoadCampaign()
        {
            if (!HasSave())
            {
                ResetCampaignState();
                return;
            }

            if (wallet != null)
            {
                foreach (ResourceKind kind in Enum.GetValues(typeof(ResourceKind)))
                {
                    wallet.Set(kind, PlayerPrefs.GetInt(SaveKey("resource." + kind), wallet.Get(kind)));
                }
            }

            if (regions != null)
            {
                foreach (WorldMapRegion region in regions)
                {
                    if (region == null)
                    {
                        continue;
                    }

                    int savedOwner = PlayerPrefs.GetInt(SaveKey("region." + region.regionId), (int)region.startingOwner);
                    // Older saves granted six regions automatically. Only Iron Gate was capturable.
                    if (!PlayerPrefs.HasKey(SaveKey("front")) && region.regionId != "iron_gate")
                        savedOwner = (int)Team.Enemy;
                    region.SetOwner(region.regionId == CampaignFront.Capital ? Team.Player : (Team)savedOwner, true);
                }
            }

            if (buildings != null)
            {
                foreach (BuildingController building in buildings)
                {
                    if (building == null)
                    {
                        continue;
                    }

                    string id = building.definition != null ? building.definition.buildingId : building.name;
                    building.SetLevel(PlayerPrefs.GetInt(SaveKey("building." + id), building.currentLevel), true);
                }
            }
        }

        void SaveCampaign()
        {
            PlayerPrefs.SetString(SaveKey("front"), JsonUtility.ToJson(front));
            strategyCommandUI?.SaveBattlefield(SaveKey("battlefield"));
            PlayerPrefs.SetInt(SaveKey("hasSave"), 1);
            if (wallet != null)
            {
                foreach (ResourceKind kind in Enum.GetValues(typeof(ResourceKind)))
                {
                    PlayerPrefs.SetInt(SaveKey("resource." + kind), wallet.Get(kind));
                }
            }

            if (regions != null)
            {
                foreach (WorldMapRegion region in regions)
                {
                    if (region != null)
                    {
                        PlayerPrefs.SetInt(SaveKey("region." + region.regionId), (int)region.owner);
                    }
                }
            }

            if (buildings != null)
            {
                foreach (BuildingController building in buildings)
                {
                    if (building == null)
                    {
                        continue;
                    }

                    string id = building.definition != null ? building.definition.buildingId : building.name;
                    PlayerPrefs.SetInt(SaveKey("building." + id), building.currentLevel);
                }
            }

            PlayerPrefs.Save();
        }

        bool HasSave()
        {
            return PlayerPrefs.GetInt(SaveKey("hasSave"), 0) == 1;
        }

        string SaveKey(string suffix)
        {
            return savePrefix + "." + suffix;
        }

        void SetWorldMapMode(bool active)
        {
            if (worldMapRoot != null)
            {
                worldMapRoot.SetActive(active || mode == CampaignMode.MainMenu);
            }

            if (mapCamera != null)
            {
                mapCamera.gameObject.SetActive(active || mode == CampaignMode.MainMenu);
                mapCamera.enabled = active || mode == CampaignMode.MainMenu;
            }

            if (worldMap != null)
            {
                worldMap.interactionEnabled = active;
            }
        }

        void SetGameplayMode(bool active)
        {
            bool regionDetailActive = active && mode == CampaignMode.RegionDetail;
            bool combatActive = active && mode == CampaignMode.Combat;
            if (combatLighting != null) combatLighting.enabled = combatActive;

            if (regionDetailRoot != null)
            {
                regionDetailRoot.SetActive(regionDetailActive);
            }

            if (regionDetailCamera != null)
            {
                regionDetailCamera.gameObject.SetActive(regionDetailActive);
                regionDetailCamera.enabled = regionDetailActive;
            }

            if (regionDetailCameraController != null)
            {
                regionDetailCameraController.inputEnabled = regionDetailActive;
            }

            if (gameplayCamera != null)
            {
                gameplayCamera.gameObject.SetActive(combatActive);
                gameplayCamera.enabled = combatActive;
            }

            if (thirdPersonCamera != null)
            {
                thirdPersonCamera.enabled = combatActive;
            }

            if (combatHudRoot != null)
            {
                combatHudRoot.SetActive(combatActive);
            }

            if (buildingPlacement != null)
            {
                buildingPlacement.visible = regionDetailActive;
            }

            if (gameplayBehaviours == null)
            {
                return;
            }

            foreach (MonoBehaviour behaviour in gameplayBehaviours)
            {
                if (behaviour != null)
                {
                    behaviour.enabled = combatActive;
                }
            }
        }

        int CountOwnedRegions()
        {
            int count = 0;
            if (regions != null)
            {
                foreach (WorldMapRegion region in regions)
                {
                    if (region != null && region.IsPlayerOwned)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        int CountPlayableRegions()
        {
            int count = 0;
            if (regions != null)
            {
                foreach (WorldMapRegion region in regions)
                {
                    if (region != null)
                    {
                        count++;
                    }
                }
            }

            return Mathf.Max(1, count);
        }

        WorldMapRegion FirstRegion()
        {
            return regions != null && regions.Length > 0 ? regions[0] : null;
        }

        static Rect CenteredRect(float width, float height)
        {
            return new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        }

        void ApplyStrategyViewColors()
        {
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.96f, 1f, 0.92f, 1f);
            RenderSettings.subtractiveShadowColor = new Color(0.2f, 0.24f, 0.28f, 1f);
            int strategyLayer = LayerMask.NameToLayer("Strategy");
            int strategyMask = strategyLayer >= 0 ? 1 << strategyLayer : -1;

            if (mapCamera != null)
            {
                mapCamera.clearFlags = CameraClearFlags.SolidColor;
                mapCamera.backgroundColor = new Color(0.08f, 0.12f, 0.14f, 1f);
                mapCamera.allowHDR = false;
                // The atlas is drawn in screen space. Skip the legacy board and its overlays.
                mapCamera.cullingMask = 0;
            }

            if (regionDetailCamera != null)
            {
                regionDetailCamera.clearFlags = CameraClearFlags.SolidColor;
                regionDetailCamera.backgroundColor = new Color(0.08f, 0.12f, 0.14f, 1f);
                regionDetailCamera.allowHDR = false;
                regionDetailCamera.cullingMask = strategyMask;
            }
        }
    }
}
