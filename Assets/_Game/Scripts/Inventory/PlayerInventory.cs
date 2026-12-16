using System;
using System.Collections.Generic;
using SekiroLike.Core;
using SekiroLike.Skills;
using SekiroLike.Weapons;
using UnityEngine;

namespace SekiroLike.Inventory
{
    // PlayerInventory owns item stacks, selected item index, and item usage effects.
    [RequireComponent(typeof(HealthComponent))]
    [RequireComponent(typeof(PostureComponent))]
    public class PlayerInventory : MonoBehaviour
    {
        public List<InventoryItemStack> items = new List<InventoryItemStack>();
        public int selectedIndex;

        public event Action OnInventoryChanged;

        HealthComponent health;
        PostureComponent posture;
        PlayerSkillTree skillTree;
        PlayerWeaponController weaponController;

        public IReadOnlyList<InventoryItemStack> Items => items;
        public InventoryItemStack SelectedStack => items.Count == 0 ? null : items[Mathf.Clamp(selectedIndex, 0, items.Count - 1)];

        void Awake()
        {
            // Awake caches the components that item effects can modify.
            health = GetComponent<HealthComponent>();
            posture = GetComponent<PostureComponent>();
            skillTree = GetComponent<PlayerSkillTree>();
            weaponController = GetComponent<PlayerWeaponController>();
            EnsureStarterItems();
        }

        void EnsureStarterItems()
        {
            // EnsureStarterItems gives old scenes a usable inventory even if the scene builder has not added pickups yet.
            if (items.Count > 0)
            {
                return;
            }

            AddItem(CreateConsumable("healing_gourd", "Healing Gourd", "Restores vitality during combat.", 3, 45f, 0f), 3);
            AddItem(CreateConsumable("pellet", "Pellet", "Slowly recovers a small amount of posture pressure.", 5, 0f, 35f), 2);
        }

        public void AddItem(ItemDefinition item, int quantity = 1)
        {
            // item describes the pickup, quantity is clamped to at least one so pickups cannot remove items.
            if (item == null)
            {
                return;
            }

            quantity = Mathf.Max(1, quantity);
            foreach (InventoryItemStack stack in items)
            {
                if (!stack.CanStackWith(item))
                {
                    continue;
                }

                stack.quantity = Mathf.Min(stack.quantity + quantity, Mathf.Max(1, item.maxStack));
                OnInventoryChanged?.Invoke();
                return;
            }

            items.Add(new InventoryItemStack { item = item.Clone(), quantity = Mathf.Min(quantity, Mathf.Max(1, item.maxStack)) });
            selectedIndex = Mathf.Clamp(selectedIndex, 0, items.Count - 1);
            OnInventoryChanged?.Invoke();
        }

        public void SelectNext(int direction)
        {
            // direction is usually -1 or 1; modulo wraps selection across all inventory slots.
            if (items.Count == 0)
            {
                selectedIndex = 0;
                return;
            }

            selectedIndex = (selectedIndex + direction) % items.Count;
            if (selectedIndex < 0)
            {
                selectedIndex += items.Count;
            }

            OnInventoryChanged?.Invoke();
        }

        public bool SelectIndex(int index)
        {
            // index is a zero-based slot number from UI; Clamp keeps invalid buttons from throwing list errors.
            if (items.Count == 0)
            {
                selectedIndex = 0;
                OnInventoryChanged?.Invoke();
                return false;
            }

            selectedIndex = Mathf.Clamp(index, 0, items.Count - 1);
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool UseSelectedItem()
        {
            // UseSelectedItem applies the selected stack's effect and consumes one unit when successful.
            InventoryItemStack stack = SelectedStack;
            if (stack == null || stack.item == null || stack.quantity <= 0)
            {
                return false;
            }

            bool used = ApplyItem(stack.item);
            if (!used)
            {
                return false;
            }

            stack.quantity--;
            if (stack.quantity <= 0)
            {
                items.RemoveAt(selectedIndex);
                selectedIndex = Mathf.Clamp(selectedIndex, 0, Mathf.Max(0, items.Count - 1));
            }

            OnInventoryChanged?.Invoke();
            return true;
        }

        bool ApplyItem(ItemDefinition item)
        {
            // ApplyItem routes each item type to health, posture, skill points, or weapon unlock/equip behavior.
            switch (item.itemType)
            {
                case ItemType.Consumable:
                    if (health != null && item.healAmount > 0f)
                    {
                        health.Heal(item.healAmount);
                    }

                    if (posture != null && item.postureRecoveryAmount > 0f)
                    {
                        posture.RecoverPosture(item.postureRecoveryAmount);
                    }

                    return item.healAmount > 0f || item.postureRecoveryAmount > 0f;
                case ItemType.SkillPoint:
                    if (skillTree == null)
                    {
                        skillTree = GetComponent<PlayerSkillTree>();
                    }

                    skillTree?.AddSkillPoints(Mathf.Max(1, item.skillPointsGranted));
                    return true;
                case ItemType.Weapon:
                    if (weaponController == null)
                    {
                        weaponController = GetComponent<PlayerWeaponController>();
                    }

                    return weaponController != null && weaponController.EquipWeapon(item.weaponId);
                default:
                    return false;
            }
        }

        public static ItemDefinition CreateConsumable(string id, string displayName, string description, int maxStack, float healAmount, float postureRecoveryAmount)
        {
            // CreateConsumable is a helper for scene builder and fallback starter inventory.
            return new ItemDefinition
            {
                id = id,
                displayName = displayName,
                description = description,
                itemType = ItemType.Consumable,
                maxStack = maxStack,
                healAmount = healAmount,
                postureRecoveryAmount = postureRecoveryAmount
            };
        }

        public static ItemDefinition CreateSkillPoint(string id, string displayName, int points)
        {
            // CreateSkillPoint creates a pickup that grants skill points when used.
            return new ItemDefinition
            {
                id = id,
                displayName = displayName,
                description = "Grants skill points for the combat arts tree.",
                itemType = ItemType.SkillPoint,
                maxStack = 9,
                skillPointsGranted = Mathf.Max(1, points)
            };
        }

        public static ItemDefinition CreateWeaponItem(string id, string displayName, string weaponId)
        {
            // CreateWeaponItem creates an inventory item that equips a weapon profile by weaponId.
            return new ItemDefinition
            {
                id = id,
                displayName = displayName,
                description = "Equips a weapon profile and its matching animation set.",
                itemType = ItemType.Weapon,
                maxStack = 1,
                weaponId = weaponId
            };
        }
    }
}
