using UnityEngine;

namespace SekiroLike.NPC
{
    // DialogueUI renders a lightweight prototype dialogue box without final UI art dependencies.
    public class DialogueUI : MonoBehaviour
    {
        public static DialogueUI Instance { get; private set; }

        public Rect boxRect = new Rect(90f, 610f, 780f, 120f);
        public string continuePrompt = "F / Y: Continue";

        NpcDialogue activeNpc;
        int lineIndex;

        public bool IsOpen => activeNpc != null;

        void Awake()
        {
            // Awake registers the singleton before PlayerInteraction tries to open or advance dialogue.
            Instance = this;
        }

        public void StartConversation(NpcDialogue npc)
        {
            // npc is the conversation source; lineIndex resets so every new talk starts from the first line.
            activeNpc = npc;
            lineIndex = 0;
        }

        public void Advance()
        {
            // Advance moves to the next dialogue line and closes the box when the NPC has no more text.
            if (activeNpc == null)
            {
                return;
            }

            lineIndex++;
            if (!activeNpc.HasLine(lineIndex))
            {
                activeNpc = null;
            }
        }

        void OnGUI()
        {
            // OnGUI draws the current dialogue box using prototype immediate-mode UI.
            if (activeNpc == null)
            {
                return;
            }

            Rect scaledRect = ScaleRect(boxRect);
            GUI.color = new Color(0f, 0f, 0f, 0.78f);
            GUI.DrawTexture(scaledRect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(scaledRect.x + 18f, scaledRect.y + 12f, scaledRect.width - 36f, 22f), activeNpc.speakerName + " - " + activeNpc.storyRole);
            GUI.Label(new Rect(scaledRect.x + 18f, scaledRect.y + 40f, scaledRect.width - 36f, 48f), activeNpc.GetLine(lineIndex));
            GUI.Label(new Rect(scaledRect.x + scaledRect.width - 170f, scaledRect.y + scaledRect.height - 28f, 160f, 20f), continuePrompt);
        }

        Rect ScaleRect(Rect source)
        {
            // source is authored at 1280x720; scaling preserves layout on different screen sizes.
            float scaleX = Screen.width / 1280f;
            float scaleY = Screen.height / 720f;
            return new Rect(source.x * scaleX, source.y * scaleY, source.width * scaleX, source.height * scaleY);
        }
    }
}
