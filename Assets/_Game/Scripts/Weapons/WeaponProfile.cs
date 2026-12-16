using System;
using UnityEngine;

namespace SekiroLike.Weapons
{
    // WeaponProfile stores model, animation controller, damage tuning, and socket offsets for one weapon.
    [Serializable]
    public class WeaponProfile
    {
        public string weaponId = "katana";
        public string displayName = "Ashina Katana";
        public WeaponCategory category = WeaponCategory.Sword;
        public GameObject weaponPrefab;
        public RuntimeAnimatorController animatorController;
        public Vector3 localPosition = Vector3.zero;
        public Vector3 localEuler = Vector3.zero;
        public Vector3 localScale = Vector3.one;
        public float healthDamageMultiplier = 1f;
        public float postureDamageMultiplier = 1f;
        public float attackSpeedMultiplier = 1f;
    }
}
