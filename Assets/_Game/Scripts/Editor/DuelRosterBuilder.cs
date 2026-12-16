using SekiroLike.AI;
using UnityEditor;
using UnityEngine;

namespace SekiroLike.EditorTools
{
    internal static class DuelRosterBuilder
    {
        const string Path="Assets/_Game/Resources/DuelBossRoster.asset";

        static Mesh Part(string name)
        {
            if(string.IsNullOrEmpty(name)) return null;
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Model3D/Heroes/Mesh/HeadParts/"+name+".fbx");
            if(!source || !source.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh)
                throw new System.InvalidOperationException("Missing head part "+name);
            return filter.sharedMesh;
        }

        [MenuItem("SekiroLike/Duel/Update commander models")]
        public static void Build()
        {
            var roster=AssetDatabase.LoadAssetAtPath<DuelBossRoster>(Path);
            bool create=!roster;
            if(create) roster=ScriptableObject.CreateInstance<DuelBossRoster>();
            DuelBossRoster.Commander Look(string region,int damage,float scale,string head,string hair,int eye,int mouth,string extra=null)
            {
                var old=roster.Find(region);
                return new DuelBossRoster.Commander {
                    region=region,breakPercent=old?.breakPercent??damage,breakSeconds=old?.breakSeconds??4,
                    scale=scale,head=Part(head),hair=Part(hair),accessory=Part(extra),
                    eyes=Part("Eye"+eye.ToString("00")),mouth=Part("Mouth"+mouth.ToString("00"))
                };
            }
            roster.commanders=new[] {
                Look("iron_gate",40,1.17f,"Head03_Brown","HeadArmor05",6,3),
                Look("storm_highlands",35,1.13f,"Head04_Grey","Hair13",2,3),
                Look("western_forest",100,1.12f,"Head02_Female","Hair07",6,1,"AC08_NinjaMask05"),
                Look("frost_pass",35,1.19f,"Head05_Santa","Eyebrow01",9,3),
                Look("desert_march",45,1.22f,"Head03_Red","HeadArmor03",12,6),
                Look("eastern_shoals",100,1.12f,"Head02_Female","Hair10",8,2,"AC07_PiratePatch"),
                Look("southern_coast",50,1.13f,"Head02_Female","Hair09",4,10,"AC06_Crown03")
            };
            if(create) AssetDatabase.CreateAsset(roster,Path);
            else EditorUtility.SetDirty(roster);
            AssetDatabase.SaveAssetIfDirty(roster);
        }
    }
}
