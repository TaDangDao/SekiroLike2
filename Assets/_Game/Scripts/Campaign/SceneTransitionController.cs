using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SekiroLike.Campaign
{
    // Full-screen fade transition used when moving between the strategy scene and boss-combat scenes.
    public class SceneTransitionController : MonoBehaviour
    {
        public float fadeOutDuration = 0.45f;
        public float holdDuration = 0.28f;
        public float fadeInDuration = 0.55f;
        public Color fadeColor = new Color(0.015f, 0.012f, 0.025f, 1f);
        public Color accentColor = new Color(1f, 0.76f, 0.18f, 1f);
        public string transitionTitle = "Chuyen tran";

        float alpha;
        bool running;
        string caption;

        public bool IsRunning => running;

        void Awake()
        {
            // The campaign scene stores this component on StrategySystems.
            // Only a dedicated fade object should survive a scene transition.
            if (GetComponent<CampaignGameFlowController>() != null) return;
            if (transform.parent != null)
            {
                transform.SetParent(null, true);
            }

            DontDestroyOnLoad(gameObject);
        }

        public void LoadScene(string sceneName, string title = null)
        {
            if (running || string.IsNullOrEmpty(sceneName))
            {
                return;
            }

            if (GetComponent<CampaignGameFlowController>() != null)
            {
                var fade = new GameObject("CampaignFade").AddComponent<SceneTransitionController>();
                fade.fadeInDuration = fadeInDuration;
                fade.fadeOutDuration = fadeOutDuration;
                fade.holdDuration = holdDuration;
                fade.LoadScene(sceneName, title ?? transitionTitle);
                running = true;
                return;
            }

            StartCoroutine(LoadSceneRoutine(sceneName, title ?? transitionTitle));
        }

        IEnumerator LoadSceneRoutine(string sceneName, string title)
        {
            running = true;
            caption = title;
            // Stream assets under the fade. Keep the current camera until the screen is covered.
            var operation = SceneManager.LoadSceneAsync(sceneName);
            if (operation != null) operation.allowSceneActivation = false;

            float timer = 0f;
            while (timer < fadeOutDuration)
            {
                timer += Time.unscaledDeltaTime;
                alpha = Mathf.Clamp01(timer / Mathf.Max(0.01f, fadeOutDuration));
                yield return null;
            }

            alpha = 1f;
            if (holdDuration > 0f)
            {
                yield return new WaitForSecondsRealtime(holdDuration);
            }

            if (operation != null) operation.allowSceneActivation = true;
            while (operation != null && !operation.isDone)
            {
                yield return null;
            }

            timer = 0f;
            while (timer < fadeInDuration)
            {
                timer += Time.unscaledDeltaTime;
                alpha = 1f - Mathf.Clamp01(timer / Mathf.Max(0.01f, fadeInDuration));
                yield return null;
            }

            alpha = 0f;
            running = false;
            if (name == "CampaignFade") Destroy(gameObject);
            caption = null;
        }

        void OnGUI()
        {
            if (alpha <= 0.001f)
            {
                return;
            }

            GUI.depth = -100;
            Color oldColor = GUI.color;
            GUI.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);

            if (string.IsNullOrEmpty(caption))
            {
                GUI.color = oldColor;
                return;
            }
            float bandHeight = Mathf.Lerp(4f, 16f, alpha);
            GUI.color = new Color(accentColor.r, accentColor.g, accentColor.b, alpha);
            GUI.DrawTexture(new Rect(0f, Screen.height * 0.5f - bandHeight * 0.5f, Screen.width, bandHeight), Texture2D.whiteTexture);

            if (!string.IsNullOrEmpty(caption))
            {
                GUIStyle style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = Mathf.RoundToInt(Mathf.Lerp(20f, 32f, alpha)),
                    fontStyle = FontStyle.Bold
                };
                GUI.color = new Color(1f, 0.9f, 0.55f, alpha);
                GUI.Label(new Rect(0f, Screen.height * 0.5f + 22f, Screen.width, 48f), caption, style);
            }

            GUI.color = oldColor;
        }
    }
}
