using SekiroLike.Player;
using UnityEngine;

namespace SekiroLike.Environment
{
    // AreaTeleportTrigger moves the player to a scripted destination when they enter a story transition volume.
    public class AreaTeleportTrigger : MonoBehaviour
    {
        public Transform destination;
        public string transitionName = "Depths Descent";
        public bool oneShot = true;

        bool used;

        void OnTriggerEnter(Collider other)
        {
            // OnTriggerEnter only affects the player, then moves their CharacterController safely to the destination.
            if (used && oneShot)
            {
                return;
            }

            PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
            if (player == null || destination == null)
            {
                return;
            }

            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller != null)
            {
                controller.enabled = false;
            }

            player.transform.position = destination.position;
            player.transform.rotation = destination.rotation;

            if (controller != null)
            {
                controller.enabled = true;
            }

            used = true;
            Debug.Log("Area transition: " + transitionName);
        }
    }
}
