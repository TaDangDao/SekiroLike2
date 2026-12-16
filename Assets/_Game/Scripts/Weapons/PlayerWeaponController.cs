using System;
using System.Collections.Generic;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Weapons
{
    // PlayerWeaponController equips weapon models, swaps matching animator controllers, and exposes weapon damage modifiers.
    public class PlayerWeaponController : MonoBehaviour
    {
        public List<WeaponProfile> weapons = new List<WeaponProfile>();
        public string startingWeaponId = "katana";
        public Transform weaponSocket;
        public Material equipmentMaterial;

        public event Action OnWeaponChanged;

        CharacterAnimatorBridge animatorBridge;
        GameObject equippedModel, offhandModel;
        int currentIndex;

        public WeaponProfile CurrentWeapon => weapons.Count == 0 ? null : weapons[Mathf.Clamp(currentIndex, 0, weapons.Count - 1)];
        public WeaponCategory CurrentCategory => CurrentWeapon != null ? CurrentWeapon.category : WeaponCategory.Sword;
        public float HealthDamageMultiplier => CurrentWeapon != null ? CurrentWeapon.healthDamageMultiplier : 1f;
        public float PostureDamageMultiplier => CurrentWeapon != null ? CurrentWeapon.postureDamageMultiplier : 1f;
        public float AttackSpeedMultiplier => CurrentWeapon != null ? Mathf.Max(0.1f, CurrentWeapon.attackSpeedMultiplier) : 1f;

        void Awake()
        {
            // Awake caches the animation bridge and equips a default profile if profiles are available.
            animatorBridge = GetComponent<CharacterAnimatorBridge>();
            if (weaponSocket == null)
            {
                weaponSocket = FindWeaponSocket();
            }

            EnsureFallbackProfile();
            if (weapons.Count > 0)
            {
                EquipWeapon(string.IsNullOrEmpty(startingWeaponId) ? weapons[0].weaponId : startingWeaponId);
            }
        }

        void EnsureFallbackProfile()
        {
            // EnsureFallbackProfile keeps old scenes functional even before the scene builder assigns real weapon models.
            if (weapons.Count > 0)
            {
                return;
            }

            weapons.Add(new WeaponProfile
            {
                weaponId = "katana",
                displayName = "Ashina Katana",
                category = WeaponCategory.Sword,
                healthDamageMultiplier = 1f,
                postureDamageMultiplier = 1f,
                attackSpeedMultiplier = 1f
            });
        }

        public bool EquipWeapon(string weaponId)
        {
            // weaponId is the stable profile id; the matching profile becomes active if found.
            int index = weapons.FindIndex(profile => profile.weaponId == weaponId);
            if (index < 0)
            {
                return false;
            }

            currentIndex = index;
            ApplyCurrentWeapon();
            return true;
        }

        public bool EquipNextWeapon()
        {
            // EquipNextWeapon cycles through all configured profiles for quick prototype testing.
            if (weapons.Count == 0)
            {
                return false;
            }

            currentIndex = (currentIndex + 1) % weapons.Count;
            ApplyCurrentWeapon();
            return true;
        }

        static void Release(ref GameObject item)
        {
            if (item == null) return;
            item.SetActive(false);
            Destroy(item);
            item = null;
        }

        GameObject Attach(WeaponProfile profile, Transform socket, Vector3 angles)
        {
            var model = Instantiate(profile.weaponPrefab, socket);
            model.name = profile.displayName + "_Equipped";
            model.transform.localPosition = profile.localPosition;
            model.transform.localRotation = Quaternion.Euler(angles);
            model.transform.localScale = profile.localScale;
            if (equipmentMaterial != null)
            {
                foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                    if (renderer.sharedMaterial == null || renderer.sharedMaterial.name == "Lit" &&
                        renderer.sharedMaterial.mainTexture == null)
                        renderer.sharedMaterial = equipmentMaterial;
            }
            RemoveColliders(model);
            return model;
        }

        void ApplyCurrentWeapon()
        {
            // ApplyCurrentWeapon swaps the visible model and matching animator controller.
            WeaponProfile profile = CurrentWeapon;
            if (profile == null)
            {
                return;
            }

            Release(ref equippedModel);
            Release(ref offhandModel);
            if (profile.weaponPrefab != null)
            {
                equippedModel = Attach(profile, weaponSocket != null ? weaponSocket : transform, profile.localEuler);
                if (profile.category == WeaponCategory.DoubleSword && animatorBridge?.animator != null)
                {
                    var left = FindDeepChild(animatorBridge.animator.transform, "weapon_l");
                    if (left != null) offhandModel = Attach(profile, left, new Vector3(0, 0, 180));
                }
            }

            if (animatorBridge != null && animatorBridge.animator != null && profile.animatorController != null)
            {
                animatorBridge.animator.runtimeAnimatorController = profile.animatorController;
                animatorBridge.animator.Rebind();
            }

            OnWeaponChanged?.Invoke();
        }

        Transform FindWeaponSocket()
        {
            // FindWeaponSocket searches the animated model for the standard right-hand weapon bone.
            Animator animator = GetComponentInChildren<Animator>();
            if (animator == null)
            {
                return null;
            }

            return FindDeepChild(animator.transform, "weapon_r");
        }

        Transform FindDeepChild(Transform root, string childName)
        {
            // root is searched recursively because imported rigs can nest bones several levels deep.
            if (root.name == childName)
            {
                return root;
            }

            foreach (Transform child in root)
            {
                Transform match = FindDeepChild(child, childName);
                if (match != null)
                {
                    return match;
                }
            }

            return null;
        }

        void RemoveColliders(GameObject root)
        {
            // Equipped weapon models are visual only; combat uses Hitbox, so imported colliders are removed.
            foreach (Collider collider in root.GetComponentsInChildren<Collider>())
            {
                Destroy(collider);
            }
        }
    }
}
