using SekiroLike.Player;
using UnityEngine;

namespace SekiroLike.Environment
{
    // FastTravelPoint represents one idol-like checkpoint that can unlock and receive player travel.
    public class FastTravelPoint : MonoBehaviour
    {
        public string pointId = "area_01_idol";
        public string displayName = "Dilapidated Shrine";
        public string areaName = "Area 1";
        public Transform arrivalPoint;
        public bool unlockedByDefault;
        public bool IsUnlocked { get; private set; }

        void Awake()
        {
            // Awake applies default unlock state and uses this transform as the arrival point when none is assigned.
            IsUnlocked = unlockedByDefault;
            if (arrivalPoint == null)
            {
                arrivalPoint = transform;
            }
        }

        public void Unlock()
        {
            // Unlock permanently enables this point for the current scene session.
            IsUnlocked = true;
        }

        void OnTriggerEnter(Collider other)
        {
            // OnTriggerEnter unlocks the point and notifies the central travel system when the player steps close.
            if (!other.GetComponentInParent<PlayerMovement>())
            {
                return;
            }

            Unlock();
            FastTravelSystem.Instance?.SetCurrentPoint(this);
        }

        void OnTriggerExit(Collider other)
        {
            // OnTriggerExit clears the active point so the prompt disappears when the player walks away.
            if (!other.GetComponentInParent<PlayerMovement>())
            {
                return;
            }

            FastTravelSystem.Instance?.ClearCurrentPoint(this);
        }
    }
}
