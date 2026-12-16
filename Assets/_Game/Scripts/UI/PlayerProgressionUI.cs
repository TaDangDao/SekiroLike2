using SekiroLike.Core;
using SekiroLike.Inventory;
using SekiroLike.Skills;
using SekiroLike.Weapons;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SekiroLike.UI
{
    // PlayerProgressionUI draws inventory, skill tree and equipment. Duel results belong to the campaign.
    public class PlayerProgressionUI : MonoBehaviour
    {
        public Combatant player;
        public PlayerInventory inventory;
        public PlayerSkillTree skillTree;
        public PlayerWeaponController weaponController;
        public bool inventoryOpen;
        public bool skillTreeOpen;

        Rect inventoryRect = new Rect(24f, 92f, 430f, 390f);
        Rect skillTreeRect = new Rect(470f, 92f, 560f, 490f);
        Vector2 inventoryScroll;
        Vector2 skillTreeScroll;
        GUIStyle headerStyle;
        GUIStyle wrapStyle;

        void Start()
        {
            // Start resolves references once for scenes built before this UI existed.
            ResolvePlayerReferences();
        }

        void Update()
        {
            if (player == null)
            {
                ResolvePlayerReferences();
            }

            if (player == null || player.IsDead) return;
            if (ReadInventoryTogglePressed())
            {
                inventoryOpen = !inventoryOpen;
            }

            if (ReadSkillTreeTogglePressed())
            {
                skillTreeOpen = !skillTreeOpen;
            }

            if (ReadClosePressed())
            {
                inventoryOpen = false;
                skillTreeOpen = false;
            }
        }

        void OnGUI()
        {
            // OnGUI draws immediate-mode prototype UI so it works without extra UI prefab assets.
            EnsureStyles();

            if (player == null || player.IsDead) return;
            if (inventoryOpen || skillTreeOpen) DrawMenuToggles();
            if (inventoryOpen)
            {
                inventoryRect = GUI.Window(43001, ClampWindowToScreen(inventoryRect), DrawInventoryWindow, "Inventory / Items");
            }

            if (skillTreeOpen)
            {
                skillTreeRect = GUI.Window(43002, ClampWindowToScreen(skillTreeRect), DrawSkillTreeWindow, "Skill Tree");
            }
        }

        void ResolvePlayerReferences()
        {
            // ResolvePlayerReferences finds the player combatant and connected progression systems in old or rebuilt scenes.
            if (player == null)
            {
                Combatant[] combatants = FindObjectsByType<Combatant>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                foreach (Combatant combatant in combatants)
                {
                    if (combatant.team == Team.Player)
                    {
                        player = combatant;
                        break;
                    }
                }
            }

            if (player == null)
            {
                return;
            }

            inventory = inventory != null ? inventory : player.GetComponent<PlayerInventory>();
            skillTree = skillTree != null ? skillTree : player.GetComponent<PlayerSkillTree>();
            weaponController = weaponController != null ? weaponController : player.GetComponent<PlayerWeaponController>();
        }

        void DrawMenuToggles()
        {
            // DrawMenuToggles exposes mouse-accessible buttons for the two progression panels.
            float x = Mathf.Max(20f, Screen.width - 294f);
            if (GUI.Button(new Rect(x, 20f, 132f, 30f), "Inventory (I)"))
            {
                inventoryOpen = !inventoryOpen;
            }

            if (GUI.Button(new Rect(x + 144f, 20f, 132f, 30f), "Skills (T)"))
            {
                skillTreeOpen = !skillTreeOpen;
            }
        }

        void DrawInventoryWindow(int windowId)
        {
            // windowId is supplied by GUI.Window; the method lists item stacks and weapon status.
            GUILayout.Label("Selected item can be used here or with U.", wrapStyle);
            inventoryScroll = GUILayout.BeginScrollView(inventoryScroll, GUILayout.Height(250f));

            if (inventory == null || inventory.Items.Count == 0)
            {
                GUILayout.Label("No items.");
            }
            else
            {
                for (int i = 0; i < inventory.Items.Count; i++)
                {
                    DrawInventorySlot(i, inventory.Items[i]);
                }
            }

            GUILayout.EndScrollView();
            DrawWeaponControls();
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 24f));
        }

        void DrawInventorySlot(int index, InventoryItemStack stack)
        {
            // index selects the slot, and stack provides the item definition plus owned quantity.
            if (stack == null || stack.item == null)
            {
                return;
            }

            bool selected = inventory != null && inventory.SelectedStack == stack;
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label((selected ? "> " : string.Empty) + stack.item.displayName + " x" + stack.quantity, headerStyle);
            if (GUILayout.Button("Select", GUILayout.Width(72f)))
            {
                inventory.SelectIndex(index);
            }

            GUI.enabled = selected;
            if (GUILayout.Button("Use", GUILayout.Width(58f)))
            {
                inventory.UseSelectedItem();
            }

            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Label(stack.item.description, wrapStyle);
            GUILayout.Label(GetItemEffectText(stack.item), wrapStyle);
            GUILayout.EndVertical();
        }

        void DrawWeaponControls()
        {
            // DrawWeaponControls shows the currently equipped weapon and lets the player cycle configured profiles.
            GUILayout.Space(6f);
            string weaponText = "Weapon: default";
            if (weaponController != null && weaponController.CurrentWeapon != null)
            {
                weaponText = "Weapon: " + weaponController.CurrentWeapon.displayName + " | " + weaponController.CurrentCategory;
            }

            GUILayout.Label(weaponText, headerStyle);
            GUI.enabled = weaponController != null && weaponController.weapons.Count > 1;
            if (GUILayout.Button("Cycle Weapon (C)"))
            {
                weaponController.EquipNextWeapon();
            }

            GUI.enabled = true;
        }

        void DrawSkillTreeWindow(int windowId)
        {
            // windowId is supplied by GUI.Window; the method lists skills with unlock and equip buttons.
            int points = skillTree != null ? skillTree.skillPoints : 0;
            GUILayout.Label("Skill Points: " + points, headerStyle);
            GUILayout.Label("Combat arts work with every configured weapon profile in this prototype.", wrapStyle);
            skillTreeScroll = GUILayout.BeginScrollView(skillTreeScroll, GUILayout.Height(390f));

            if (skillTree == null || skillTree.skills.Count == 0)
            {
                GUILayout.Label("No skills configured.");
            }
            else
            {
                foreach (SkillDefinition skill in skillTree.skills)
                {
                    DrawSkillNode(skill);
                }
            }

            GUILayout.EndScrollView();
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 24f));
        }

        void DrawSkillNode(SkillDefinition skill)
        {
            // skill supplies cost, prerequisite, status, and combat tuning shown by the tree panel.
            if (skill == null)
            {
                return;
            }

            bool unlocked = skillTree.IsUnlocked(skill.id);
            bool equipped = unlocked && skillTree.equippedSkill == skill.id;
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label(skill.displayName + " - " + GetSkillStatusText(skill, unlocked, equipped), headerStyle);
            GUILayout.Label(skill.description, wrapStyle);
            GUILayout.Label("Cost: " + skill.skillPointCost + " SP | Weapon: " + skill.allowedWeapons + " | Hits: " + Mathf.Max(1, skill.hitCount), wrapStyle);
            if (skill.hasPrerequisite)
            {
                GUILayout.Label("Requires: " + skill.prerequisite, wrapStyle);
            }

            GUILayout.BeginHorizontal();
            GUI.enabled = !unlocked && skillTree.CanUnlock(skill.id);
            if (GUILayout.Button("Unlock"))
            {
                skillTree.TryUnlock(skill.id);
            }

            GUI.enabled = unlocked && !equipped;
            if (GUILayout.Button("Equip"))
            {
                skillTree.TryEquip(skill.id);
            }

            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        Rect ClampWindowToScreen(Rect rect)
        {
            // rect is clamped so draggable windows cannot disappear fully outside the game view.
            rect.x = Mathf.Clamp(rect.x, 8f, Mathf.Max(8f, Screen.width - rect.width - 8f));
            rect.y = Mathf.Clamp(rect.y, 58f, Mathf.Max(58f, Screen.height - rect.height - 8f));
            return rect;
        }

        string GetItemEffectText(ItemDefinition item)
        {
            // item effect text makes prototype items readable without needing icons yet.
            if (item.itemType == ItemType.Consumable)
            {
                return "Heal +" + item.healAmount + " | Posture -" + item.postureRecoveryAmount;
            }

            if (item.itemType == ItemType.SkillPoint)
            {
                return "Grants +" + item.skillPointsGranted + " skill points.";
            }

            if (item.itemType == ItemType.Weapon)
            {
                return "Equips weapon profile: " + item.weaponId;
            }

            return item.itemType.ToString();
        }

        string GetSkillStatusText(SkillDefinition skill, bool unlocked, bool equipped)
        {
            // The status string gives immediate feedback about each skill's progression state.
            if (equipped)
            {
                return "Equipped";
            }

            if (unlocked)
            {
                return "Unlocked";
            }

            if (skillTree != null && skillTree.CanUnlock(skill.id))
            {
                return "Can Unlock";
            }

            return "Locked";
        }

        void EnsureStyles()
        {
            // EnsureStyles lazily creates reusable GUIStyle instances for readable immediate-mode UI.
            if (headerStyle != null) return;

            headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };

            wrapStyle = new GUIStyle(GUI.skin.label)
            {
                wordWrap = true
            };
        }

        bool ReadInventoryTogglePressed()
        {
            // ReadInventoryTogglePressed abstracts input backend differences for the I key.
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.iKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.I);
#endif
        }

        bool ReadSkillTreeTogglePressed()
        {
            // ReadSkillTreeTogglePressed abstracts input backend differences for the T key.
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.tKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.T);
#endif
        }

        bool ReadClosePressed()
        {
            // ReadClosePressed closes open progression windows with Escape.
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}
