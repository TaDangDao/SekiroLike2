using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Campaign
{
    // Only this component can finish a duel. The result survives the scene change once.
    public class CampaignCombatSceneBridge : MonoBehaviour
    {
        public static bool Returning { get; private set; }
        static (bool training, string region, string message, bool retry) result;
        public string savePrefix = "sekiro_like_campaign";
        public string strategySceneName = "SekiroLike_StrategyCampaign";
        public Combatant boss;
        public Combatant hero;
        public SceneTransitionController transition;
        public string returnTitle = "Chiếm thành";
        public bool Practice { get; private set; }
        string region;
        DuelSequence sequence;
        DuelPresentation presentation;

        public void PlayIntroduction(CombatSceneController scene)
        {
            presentation = Resources.Load<DuelPresentation>("DuelPresentation");
            if (!presentation) return;
            sequence = gameObject.AddComponent<DuelSequence>();
            sequence.Begin(scene, this, presentation, region);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetReturn()
        {
            Returning = false;
            result = default;
        }

        public static (bool training, string region, string message, bool retry) ConsumeReturn()
        {
            var value = result;
            ResetReturn();
            return value;
        }

        public void Bind(string id, bool practice)
        {
            region = id;
            Practice = practice;
            hero.Health.OnDeath += HandleDefeat;
            boss.Health.OnDeath += HandleBossDefeated;
        }

        void HandleDefeat() => Finish(false, false);
        void HandleBossDefeated() => Finish(true, false);
        public void Retreat() => Finish(false, true);

        void OnDestroy()
        {
            if (hero != null && hero.Health != null) hero.Health.OnDeath -= HandleDefeat;
            if (boss != null && boss.Health != null) boss.Health.OnDeath -= HandleBossDefeated;
        }

        void Update()
        {
            if (UnityEngine.InputSystem.Keyboard.current?.f10Key.wasPressedThisFrame == true) Retreat();
        }

        void Finish(bool won, bool retreat)
        {
            if (Returning) return;
            Returning = true;
            string title = retreat ? "Rút lui" : presentation ? presentation.Title(won, Practice)
                : won ? (Practice ? "Thắng trận tập" : returnTitle) : "Thất bại";
            bool retry = !Practice && !won && !retreat;
            result = (Practice || retry, region, title, retry);
            if (!Practice && won)
            {
                PlayerPrefs.SetString(Key("captured"), region);
                PlayerPrefs.SetInt(Key("hasSave"), 1);
                PlayerPrefs.SetInt(Key("region." + region), (int)Team.Player);
            }
            else if (!Practice)
            {
                PlayerPrefs.SetString(Key("lastDuel"), region);
                PlayerPrefs.SetString(Key("duelResult"), title);
            }
            PlayerPrefs.DeleteKey(Key("pendingRegionId"));
            PlayerPrefs.DeleteKey(Key("trainingRegionId"));
            PlayerPrefs.Save();
            if (!retreat && sequence)
                sequence.End(won, Practice, title, () => ReturnToMap(string.Empty));
            else
            {
                if (sequence) sequence.Retreat();
                ReturnToMap(title);
            }
        }

        void ReturnToMap(string title)
        {
            if (transition == null || transition.IsRunning)
                transition = new GameObject("CampaignFade").AddComponent<SceneTransitionController>();
            transition.LoadScene(strategySceneName, title);
        }

        string Key(string suffix) => savePrefix + "." + suffix;
    }
}
