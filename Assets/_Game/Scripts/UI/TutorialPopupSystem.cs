using System.Collections.Generic;
using UnityEngine;

namespace SekiroLike.UI
{
    // TutorialPopupSystem displays short lessons, story beats, and combat warnings without requiring final UI assets.
    public class TutorialPopupSystem : MonoBehaviour
    {
        public static TutorialPopupSystem Instance { get; private set; }

        [TextArea(2, 5)] public string openingTitle = "The Drowned Bell";
        [TextArea(3, 8)] public string openingBody =
            "You wake beneath a bell that never rings. The drowned clan of Kaigan Hollow bound their heir to a storm, and every death pulls the valley closer to silence.";
        public float openingDelay = 0.5f;
        public float defaultDuration = 5f;
        public Rect popupRect = new Rect(380f, 70f, 520f, 126f);
        public Rect warningRect = new Rect(390f, 218f, 500f, 64f);

        readonly Queue<PopupMessage> queuedMessages = new Queue<PopupMessage>();
        readonly HashSet<string> shownKeys = new HashSet<string>();
        PopupMessage currentMessage;
        string activeWarning;
        float currentEndsAt;
        float warningEndsAt;

        void Awake()
        {
            // Awake registers the global instance before other gameplay scripts try to show popups.
            // The singleton lets gameplay scripts raise lessons without holding scene references.
            Instance = this;
        }

        bool duel;
        public void SuppressLessons() => duel = true;

        void Start()
        {
            // Start queues the opening text after Awake so Instance is ready and all UI defaults are initialized.
            // The opening story beat teaches the premise as soon as the prototype scene starts.
            Show(openingTitle, openingBody, defaultDuration + 2f, "story_opening", true, true);
        }

        void Update()
        {
            // Update advances popup timers using unscaled time so messages continue during slow motion or pauses.
            // Popups are queued so combat warnings and story text do not overwrite each other instantly.
            if (currentMessage.title == null && queuedMessages.Count > 0 && Time.unscaledTime >= openingDelay)
            {
                currentMessage = queuedMessages.Dequeue();
                currentEndsAt = Time.unscaledTime + currentMessage.duration;
            }

            if (currentMessage.title != null && Time.unscaledTime >= currentEndsAt)
            {
                currentMessage = default;
            }

            if (!string.IsNullOrEmpty(activeWarning) && Time.unscaledTime >= warningEndsAt)
            {
                activeWarning = null;
            }
        }

        public void Show(string title, string body, float duration = -1f, string key = null, bool onlyOnce = true, bool priority = false)
        {
            // title/body are displayed text, duration controls seconds on screen, key prevents repeats,
            // onlyOnce enables one-shot tutorials, and priority immediately replaces the current queued popup.
            // Keys prevent the same area tutorial from repeating every time the player re-enters a trigger.
            if (onlyOnce && !string.IsNullOrEmpty(key) && shownKeys.Contains(key))
            {
                return;
            }

            if (!string.IsNullOrEmpty(key))
            {
                shownKeys.Add(key);
            }

            PopupMessage message = new PopupMessage
            {
                title = title,
                body = body,
                duration = duration > 0f ? duration : defaultDuration
            };

            if (priority)
            {
                currentMessage = message;
                currentEndsAt = Time.unscaledTime + message.duration;
                return;
            }

            queuedMessages.Enqueue(message);
        }

        public void ShowWarning(string message, float duration = 2f)
        {
            // message is the warning text; duration is short because warnings describe immediate combat threats.
            // Warnings are separate from story popups because boss attacks need immediate readability.
            activeWarning = message;
            warningEndsAt = Time.unscaledTime + duration;
        }

        void OnGUI()
        {
            // OnGUI draws prototype UI every repaint using scaled rectangles from the authored 1280x720 layout.
            // OnGUI keeps the prototype UI self-contained while the mechanics are still changing.
            if (currentMessage.title != null && !duel)
            {
                DrawPopup(ScaleRect(popupRect), currentMessage.title, currentMessage.body);
            }

            if (!string.IsNullOrEmpty(activeWarning))
            {
                DrawWarning(ScaleRect(warningRect), activeWarning);
            }
        }

        void DrawPopup(Rect rect, string title, string body)
        {
            // rect is already screen-scaled; title and body are drawn inside padded sub-rectangles.
            // The dark box keeps tutorial text readable over bright arenas and water.
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.85f, 0.55f, 1f);
            GUI.Label(new Rect(rect.x + 18f, rect.y + 12f, rect.width - 36f, 24f), title);
            GUI.color = Color.white;
            GUI.Label(new Rect(rect.x + 18f, rect.y + 42f, rect.width - 36f, rect.height - 52f), body);
        }

        void DrawWarning(Rect rect, string message)
        {
            // rect is the warning banner area; message is centered in a compact amber combat tell.
            // Warning text uses a separate amber banner for lightning and phase shift tells.
            GUI.color = new Color(0.2f, 0.08f, 0.02f, 0.88f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.75f, 0.2f, 1f);
            GUI.Label(new Rect(rect.x + 16f, rect.y + 20f, rect.width - 32f, 24f), message);
            GUI.color = Color.white;
        }

        Rect ScaleRect(Rect source)
        {
            // source is authored for 1280x720; multiplying by screen ratios preserves relative placement.
            // UI coordinates are authored at 1280x720 and scaled to the current screen.
            float scaleX = Screen.width / 1280f;
            float scaleY = Screen.height / 720f;
            return new Rect(source.x * scaleX, source.y * scaleY, source.width * scaleX, source.height * scaleY);
        }

        struct PopupMessage
        {
            public string title;
            public string body;
            public float duration;
        }
    }
}
