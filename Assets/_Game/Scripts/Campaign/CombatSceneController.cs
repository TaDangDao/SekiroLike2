using SekiroLike.AI;
using SekiroLike.Core;
using SekiroLike.Inventory;
using UnityEngine;

namespace SekiroLike.Campaign
{
    // The combat scene has no dependency on the RTS board, wallet or campaign UI.
    public sealed class CombatSceneController : MonoBehaviour
    {
        public string savePrefix = "sekiro_like_campaign";
        public string strategySceneName = "SekiroLike_StrategyCampaign";
        public PlayerInventory inventory;
        public Camera gameplayCamera;
        public GameObject combatHudRoot;
        public BossEnemyAI arenaBoss;

        void Start()
        {
            string trainingId = PlayerPrefs.GetString(savePrefix + ".trainingRegionId", "");
            bool practice = !string.IsNullOrEmpty(trainingId);
            string regionId = practice ? trainingId : PlayerPrefs.GetString(savePrefix + ".pendingRegionId", "");
            string requested = CampaignFront.Commander(regionId);
            var opponents = FindObjectsByType<BossEnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var chosen = System.Array.Find(opponents, candidate => candidate.name == requested);
            var history = practice ? JsonUtility.FromJson<CampaignFront>(PlayerPrefs.GetString(savePrefix + ".front", "{}")) : null;
            if (arenaBoss == null || chosen == null || (practice && history?.CanPractice(regionId) != true))
            {
                // A direct reload has no opponent. Never expose the sandbox arena.
                PlayerPrefs.DeleteKey(savePrefix + ".trainingRegionId");
                PlayerPrefs.DeleteKey(savePrefix + ".pendingRegionId");
                UnityEngine.SceneManagement.SceneManager.LoadScene(strategySceneName);
                return;
            }
            var stage = DuelArena.Load(regionId);
            var setting = stage.GetComponent<DuelArena>();
            // The original court rests on the prototype plateau. The other stages have
            // their own floor and sit outside the prototype's scenery and triggers.
            var spawn = arenaBoss.transform.position + (setting ? Vector3.right * 320 : Vector3.zero);
            arenaBoss = chosen;
            var arena = arenaBoss.gameObject;
            arena.SetActive(true);
            var body = arena.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;
            arena.transform.SetPositionAndRotation(spawn, Quaternion.Euler(0, 180, 0));
            if (body != null) body.enabled = true;
            foreach (var ai in FindObjectsByType<SekiroLike.AI.BaseEnemyAI>(FindObjectsSortMode.None))
                ai.gameObject.SetActive(false);
            foreach (var other in opponents)
                if (other.gameObject != arena) other.gameObject.SetActive(false);

            Transform player = inventory.transform;
            var motor = player.GetComponent<CharacterController>();
            motor.enabled = false;
            player.SetPositionAndRotation(arena.transform.position + new Vector3(0, 0.15f, -11), Quaternion.identity);
            motor.enabled = true;
            var center = arena.transform.position + Vector3.back * 5.5f;
            Instantiate(stage, center, Quaternion.identity);
            gameplayCamera.GetComponent<SekiroLike.CameraSystem.ThirdPersonCamera>()?.SetCourtyard(center,13.15f);
            IronGateCourtyard.SetLighting(gameplayCamera, setting);
            arenaBoss.target = player;
            var target = arena.GetComponentInChildren<SekiroLike.Combat.Targetable>();
            player.GetComponent<SekiroLike.Player.LockOnController>()?.Focus(target);
            var bridge = gameObject.AddComponent<CampaignCombatSceneBridge>();
            bridge.hero = inventory.GetComponent<Combatant>();
            bridge.boss = arena.GetComponent<Combatant>();
            bridge.savePrefix = savePrefix;
            bridge.strategySceneName = strategySceneName;
            arenaBoss.ConfigureDuel(regionId, bridge.hero);
            bridge.Bind(regionId, practice);
            bridge.transition = FindFirstObjectByType<SceneTransitionController>();
            combatHudRoot.GetComponent<SekiroLike.UI.DebugCombatUI>()?.SetCampaignDuel(practice,bridge.boss);
            var tutorials = FindFirstObjectByType<SekiroLike.UI.TutorialPopupSystem>();
            if (tutorials != null) tutorials.SuppressLessons();
            bridge.PlayIntroduction(this);
        }
    }
}
