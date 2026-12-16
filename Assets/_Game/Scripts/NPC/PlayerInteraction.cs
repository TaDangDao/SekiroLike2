using SekiroLike.Player;
using UnityEngine;

namespace SekiroLike.NPC
{
    // PlayerInteraction finds the nearest NPC in front of the player and opens or advances dialogue.
    [RequireComponent(typeof(PlayerInputHandler))]
    public class PlayerInteraction : MonoBehaviour
    {
        public float interactionRange = 3.2f;
        public float maxViewAngle = 70f;
        public Transform cameraTransform;
        public NpcDialogue CurrentCandidate { get; private set; }

        PlayerInputHandler input;

        void Awake()
        {
            // Awake caches input so Update can react to one-frame interact presses.
            input = GetComponent<PlayerInputHandler>();
        }

        void Update()
        {
            // Update refreshes the best NPC candidate, advances open dialogue, or starts a new conversation.
            CurrentCandidate = FindCandidate();

            if (!input.InteractPressed)
            {
                return;
            }

            DialogueUI dialogueUI = DialogueUI.Instance;
            if (dialogueUI != null && dialogueUI.IsOpen)
            {
                dialogueUI.Advance();
                return;
            }

            if (CurrentCandidate != null && dialogueUI != null)
            {
                dialogueUI.StartConversation(CurrentCandidate);
            }
        }

        NpcDialogue FindCandidate()
        {
            // FindCandidate searches nearby NPCs and returns the closest one inside the camera view cone.
            var npcs = NpcDialogue.Active;
            Transform view = GetViewTransform();
            NpcDialogue best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < npcs.Count; i++)
            {
                var npc = npcs[i];
                Vector3 toNpc = npc.DialoguePoint - transform.position;
                float distance = toNpc.magnitude;
                if (distance > Mathf.Min(interactionRange, npc.interactionRadius))
                {
                    continue;
                }

                float angle = Vector3.Angle(view.forward, npc.DialoguePoint - view.position);
                if (angle > maxViewAngle)
                {
                    continue;
                }

                float score = distance + angle * 0.05f;
                // The score prefers nearby NPCs and lightly penalizes NPCs farther from the center of view.
                if (score < bestScore)
                {
                    bestScore = score;
                    best = npc;
                }
            }

            return best;
        }

        Transform GetViewTransform()
        {
            // GetViewTransform returns the assigned camera, lazily caches Camera.main, then falls back to the player.
            if (cameraTransform != null)
            {
                return cameraTransform;
            }

            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                cameraTransform = mainCamera.transform;
                return cameraTransform;
            }

            return transform;
        }
    }
}
