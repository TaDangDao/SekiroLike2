using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SekiroLike.EditorTools
{
    // Add the duel states in place so prefabs, scenes and the cinematic profiles keep their GUIDs.
    public static class DuelMotionBuilder
    {
        static readonly string[] Families = { "SwordAndShield", "DoubleSword", "Spear", "SingleSword",
            "TwoHandSword", "MagicWand", "Bow" };

        [MenuItem("SekiroLike/Duel/Update combat motions")]
        public static void UpdateControllers()
        {
            foreach (string family in Families)
            {
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(
                    "Assets/_Game/Animations/" + family + "Prototype.controller");
                AddMotions(controller, family);
                AssetDatabase.SaveAssetIfDirty(controller);
            }
        }

        public static void AddMotions(AnimatorController controller, string family)
        {
            if (!Families.Contains(family)) return;
            var machine = controller.layers[0].stateMachine;
            string folder = family == "Bow" ? "BowAndArrow" : family;
            string suffix = family == "TwoHandSword" ? "THS" : folder;
            bool shield = family == "SwordAndShield";
            string root = "Assets/Model3D/Heroes/Animation/" + folder + "/";
            string dash = shield ? "_InPlace_" : "_Battle_InPlace_";
            int row = 0;
            void Add(string key, string path, float duration)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(root + path + ".fbx");
                if (!clip || !clip.isHumanMotion) throw new InvalidOperationException(root + path);
                string name = "Duel" + key;
                var state = machine.states.FirstOrDefault(s => s.state.name == name).state;
                if (!state) state = machine.AddState(name, new Vector3(1150, 50 + row * 60, 0));
                row++;
                state.motion = clip;
                state.speed = clip.length / duration;
                EditorUtility.SetDirty(state);
            }
            Add("Left", "InPlace/DashLFT" + dash + suffix, .32f);
            Add("Right", "InPlace/Dash" + (shield ? "RHT" : "RGT") + dash + suffix, .32f);
            Add("Back", "InPlace/DashBWD" + dash + suffix, .32f);
            Add("Rush", "InPlace/DashFWD" + dash + suffix, .32f);
            Add("Leap", "InPlace/JumpFull" + (shield ? "_" : "") + "Spin_InPlace_" + suffix, 1.05f);
            string attack = shield ? "SwordAndShiled" : suffix;
            Add("Quick", "Attack01_" + attack, .52f);
            Add("Cross", "Attack02_" + attack, .68f);
            Add("Heavy", "Attack03_" + (family == "MagicWand" ? "Start_" : "") + attack, .98f);
            Add("Finish", "Attack04_" + attack, .82f);
            EditorUtility.SetDirty(controller);
        }
    }
}
