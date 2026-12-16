using SekiroLike.Player;
using UnityEngine;

namespace SekiroLike.Environment
{
    // WaterVolume marks an area where the CharacterController switches into swim movement.
    [RequireComponent(typeof(Collider))]
    public class WaterVolume : MonoBehaviour
    {
        public float surfaceOffset = 0.5f;
        public Color gizmoColor = new Color(0.1f, 0.55f, 1f, 0.25f);

        public float SurfaceY => transform.position.y + surfaceOffset;

        void Reset()
        {
            // Reset makes newly added water volumes triggers in the editor.
            // Water must be a trigger so it changes movement without blocking the player.
            GetComponent<Collider>().isTrigger = true;
        }

        void Awake()
        {
            // Awake enforces trigger behavior at runtime even when the scene builder creates the volume.
            // Runtime enforcement protects water volumes created by the scene builder.
            GetComponent<Collider>().isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            // other is the entering collider; parent lookup finds the player's movement component.
            // Entering water hands control to PlayerMovement so only the player receives swim physics.
            PlayerMovement movement = other.GetComponentInParent<PlayerMovement>();
            if (movement != null)
            {
                movement.EnterWater(this);
            }
        }

        void OnTriggerStay(Collider other)
        {
            // other can remain inside overlapping water volumes; refreshing keeps the active volume current.
            // Staying in water refreshes the active volume if the player crosses overlapping pools.
            PlayerMovement movement = other.GetComponentInParent<PlayerMovement>();
            if (movement != null)
            {
                movement.EnterWater(this);
            }
        }

        void OnTriggerExit(Collider other)
        {
            // other is checked against PlayerMovement, which verifies that this exact volume is active before leaving.
            // Leaving water returns the player to normal gravity and ground movement.
            PlayerMovement movement = other.GetComponentInParent<PlayerMovement>();
            if (movement != null)
            {
                movement.ExitWater(this);
            }
        }

        void OnDrawGizmosSelected()
        {
            // OnDrawGizmosSelected shows both the trigger bounds and the computed SurfaceY plane.
            // The gizmo previews the trigger volume and approximate swim surface in the editor.
            Gizmos.color = gizmoColor;
            Gizmos.DrawCube(transform.position, transform.lossyScale);
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(new Vector3(transform.position.x, SurfaceY, transform.position.z), new Vector3(transform.lossyScale.x, 0.05f, transform.lossyScale.z));
        }
    }
}
