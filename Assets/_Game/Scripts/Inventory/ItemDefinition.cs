using System;
using UnityEngine;

namespace SekiroLike.Inventory
{
    // ItemType controls how PlayerInventory applies an item when the player uses it.
    public enum ItemType
    {
        Consumable,
        KeyItem,
        SkillPoint,
        Weapon
    }

    // ItemDefinition is a lightweight serializable item record used by pickups and inventory stacks.
    [Serializable]
    public class ItemDefinition
    {
        public string id = "healing_gourd";
        public string displayName = "Healing Gourd";
        [TextArea(2, 4)] public string description = "Restores vitality.";
        public ItemType itemType = ItemType.Consumable;
        public int maxStack = 9;
        public float healAmount = 45f;
        public float postureRecoveryAmount = 0f;
        public int skillPointsGranted = 0;
        public string weaponId;

        public ItemDefinition Clone()
        {
            // Clone creates a separate editable item instance so runtime pickups do not mutate shared defaults.
            return (ItemDefinition)MemberwiseClone();
        }
    }

    // InventoryItemStack stores one item definition plus the current quantity owned.
    [Serializable]
    public class InventoryItemStack
    {
        public ItemDefinition item = new ItemDefinition();
        public int quantity = 1;

        public bool CanStackWith(ItemDefinition other)
        {
            // other stacks with this slot when both definitions use the same stable id.
            return item != null && other != null && item.id == other.id;
        }
    }
}
