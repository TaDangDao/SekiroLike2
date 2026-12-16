using System.Collections.Generic;
using UnityEngine;

namespace SekiroLike.NPC
{
    // NpcDialogue stores prototype story text and interaction metadata for a single NPC.
    public class NpcDialogue : MonoBehaviour
    {
        static readonly List<NpcDialogue> active = new List<NpcDialogue>();
        internal static IReadOnlyList<NpcDialogue> Active => active;

        void OnEnable() => active.Add(this);
        void OnDisable() => active.Remove(this);

        public string speakerName = "Wanderer";
        public string storyRole = "Local survivor";
        [TextArea(2, 4)] public string[] lines;
        public float interactionRadius = 3f;
        public Transform lookAtPoint;

        public Vector3 DialoguePoint => lookAtPoint != null ? lookAtPoint.position : transform.position + Vector3.up * 1.5f;

        public string GetLine(int index)
        {
            // index is the requested dialogue line; Clamp keeps accidental out-of-range reads safe.
            if (lines == null || lines.Length == 0)
            {
                return "...";
            }

            return lines[Mathf.Clamp(index, 0, lines.Length - 1)];
        }

        public bool HasLine(int index)
        {
            // index is valid only inside the current lines array and is used by DialogueUI to know when to close.
            return lines != null && index >= 0 && index < lines.Length;
        }

        void OnDrawGizmosSelected()
        {
            // OnDrawGizmosSelected previews the interaction radius used by PlayerInteraction.
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, interactionRadius);
        }
    }
}
