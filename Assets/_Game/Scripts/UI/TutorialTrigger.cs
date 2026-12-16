using UnityEngine;

namespace SekiroLike.UI
{
    // TutorialTrigger shows a popup when the player enters an invisible teaching volume.
    [RequireComponent(typeof(Collider))]
    public class TutorialTrigger : MonoBehaviour
    {
        public string key = "tutorial";
        public string title = "Lesson";
        [TextArea(2, 5)] public string body = "Tutorial text.";
        public float duration = 5f;
        public bool onlyOnce = true;

        void Reset()
        {
            // Reset runs in the editor when added, making the collider a non-blocking tutorial volume.
            // Trigger colliders are expected so the player can pass through the teaching volume.
            GetComponent<Collider>().isTrigger = true;
        }

        void Awake()
        {
            // Awake enforces trigger mode at runtime for scene-builder-created objects.
            // Awake enforces trigger behavior even if the component is added by code.
            GetComponent<Collider>().isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            // other is the entering collider; parent lookup handles CharacterController child colliders.
            // The prototype player owns a CharacterController, so checking the tag and parent keeps this broad but safe.
            if (!other.CompareTag("Player") && other.GetComponentInParent<SekiroLike.Player.PlayerMovement>() == null)
            {
                return;
            }

            TutorialPopupSystem.Instance?.Show(title, body, duration, key, onlyOnce);
        }
    }
}
