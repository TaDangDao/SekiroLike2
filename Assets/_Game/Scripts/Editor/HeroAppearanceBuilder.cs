using System.Linq;
using SekiroLike.Weapons;
using UnityEditor;
using UnityEngine;

namespace SekiroLike.EditorTools
{
    // Resolve the modular parts once during authoring, including inactive encounter actors.
    internal static class HeroAppearanceBuilder
    {
        const string Parts = "Assets/Model3D/Heroes/Mesh/HeadParts/";
        const string Atlas = "Assets/_Game/Strategy/Resources/CampaignHero.mat";
        static readonly Quaternion HeadRotation = Quaternion.Euler(90, 270, 0);

        static void Record(Object target)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            EditorUtility.SetDirty(target);
        }

        static void SetActive(GameObject part, bool active)
        {
            if (part.activeSelf == active) return;
            part.SetActive(active);
            Record(part);
        }

        static void Rotate(Transform part, Quaternion rotation)
        {
            if (part.localRotation == rotation) return;
            part.localRotation = rotation;
            Record(part);
        }

        static void AddFeature(Transform head, string name)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Parts + name + ".fbx");
            var feature = (GameObject)PrefabUtility.InstantiatePrefab(source, head);
            feature.layer = head.gameObject.layer;
            feature.transform.localPosition = Vector3.zero;
            feature.transform.localScale = Vector3.one;
            Rotate(feature.transform, HeadRotation);
        }

        // The pack's reference rig uses different local axes for individual meshes.
        static Vector3 SocketEuler(string mesh, bool left) => mesh switch
        {
            "Shield01" => new Vector3(0,270,90),
            "Shield08" => new Vector3(0,270,270),
            "Bows" or "BowsSkinnedMesh" => new Vector3(0,270,0),
            "OHS12_Sword" when left => new Vector3(0,270,180),
            "OHS12_Sword" or "THS03_Sword" or "OHS13_Axe" or "OHS14_Hammer" => new Vector3(0,90,0),
            _ => Vector3.zero
        };

        static void ConfigureItem(Transform item, bool left)
        {
            var path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(item);
            var source = System.IO.Path.GetFileNameWithoutExtension(path);
            Rotate(item, Quaternion.Euler(SocketEuler(source, left)));
            if (source != "Bows" && source != "BowsSkinnedMesh") return;
            foreach (var variant in item.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (variant.name.StartsWith("Bow")) SetActive(variant.gameObject, variant.name == "Bow01");
        }

        public static void Prepare(Animator model)
        {
            var rig = model.GetComponentsInChildren<Transform>(true);
            var head = rig.First(t => t.name == "head");
            var left = rig.First(t => t.name == "weapon_l");
            var right = rig.First(t => t.name == "weapon_r");
            bool soldier = model.name == "HeroModel";
            var material = AssetDatabase.LoadAssetAtPath<Material>(Atlas);
            if (material == null || material.mainTexture == null)
                throw new System.InvalidOperationException("Missing CampaignHero atlas");

            bool eyes = false, mouth = false;
            foreach (Transform part in head)
            {
                if (!part.gameObject.activeSelf || !part.TryGetComponent<MeshRenderer>(out _)) continue;
                eyes |= part.name.StartsWith("Eye") && !part.name.StartsWith("Eyebrow");
                mouth |= part.name.StartsWith("Mouth");
                Rotate(part, HeadRotation);
            }
            if (!eyes) AddFeature(head, soldier ? "Eye03" : "Eye01");
            if (!mouth) AddFeature(head, "Mouth01");

            // The archery clip expects the bow on the left hand.
            var bow = right.Cast<Transform>().FirstOrDefault(t => t.name.EndsWith("_PrimaryWeapon") &&
                t.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r => r.name == "Bow01"));
            if (bow != null)
            {
                bow.SetParent(left, false);
                bow.localPosition = Vector3.zero;
                Record(bow);
            }
            foreach (var socket in new[] {left, right})
            {
                foreach (Transform child in socket)
                {
                    if (!child.gameObject.activeSelf) continue;
                    if (soldier && child.name != "LeftWeapon" && child.name != "RightWeapon")
                    {
                        // MC prefabs already ship with a different set equipped.
                        if (child.GetComponentInChildren<Renderer>(true) != null)
                            SetActive(child.gameObject, false);
                        continue;
                    }
                    ConfigureItem(child, socket == left);
                }
            }

            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer) continue;
                var current = renderer.sharedMaterial;
                if (current != null && (current.mainTexture != null || current.name != "Lit")) continue;
                renderer.sharedMaterial = material;
                Record(renderer);
            }

            var player = model.GetComponentInParent<PlayerWeaponController>(true);
            if (player == null) return;
            player.equipmentMaterial = material;
            foreach (var profile in player.weapons)
                if (profile.weaponPrefab != null)
                    profile.localEuler = SocketEuler(profile.weaponPrefab.name, false);
            Record(player);
        }
    }
}
