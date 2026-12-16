using UnityEngine;

namespace SekiroLike.Inventory
{
    // ItemPickup transfers an item stack to the player inventory when the player enters its trigger.
    [RequireComponent(typeof(Collider))]
    public class ItemPickup : MonoBehaviour
    {
        public ItemDefinition item = new ItemDefinition();
        public int quantity = 1;
        public bool destroyAfterPickup = true;

        void Reset()
        {
            // Reset makes editor-created pickups non-blocking by default.
            GetComponent<Collider>().isTrigger = true;
        }

        void Awake()
        {
            // Awake enforces trigger mode for pickups created by the scene builder.
            GetComponent<Collider>().isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            // other is the collider entering the pickup volume; parent lookup supports nested player colliders.
            PlayerInventory inventory = other.GetComponentInParent<PlayerInventory>();
            if (inventory == null)
            {
                return;
            }

            inventory.AddItem(item, quantity);
            if (destroyAfterPickup)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
