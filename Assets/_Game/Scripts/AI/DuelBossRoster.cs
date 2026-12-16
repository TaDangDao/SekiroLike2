using System;
using UnityEngine;

namespace SekiroLike.AI
{
    [CreateAssetMenu(menuName="SekiroLike/Duel boss roster")]
    public sealed class DuelBossRoster : ScriptableObject
    {
        [Serializable]
        public sealed class Commander
        {
            public string region;
            [Range(1,100), Tooltip("Phần trăm máu tối đa bị mất khi người chơi đánh lúc vỡ thế. 100 để kết liễu.")]
            public int breakPercent;
            [Range(2,6)] public float breakSeconds=4;
            public Mesh head, hair, eyes, mouth, accessory;
            public float scale=1;

            public int BreakDamage(float maximum) => Mathf.CeilToInt(maximum * breakPercent / 100f);

            public void Dress(Animator actor)
            {
                // Reuse the original humanoid skeleton, atlas and sockets. Never touch equipment.
                actor.transform.localScale*=scale;
                var socket=actor.GetBoneTransform(HumanBodyBones.Head);
                if(!socket) return;
                MeshFilter face=null;
                foreach(Transform part in socket)
                {
                    if(!part.TryGetComponent<MeshFilter>(out var mesh)) continue;
                    if(part.name.EndsWith("_HeadModel")) { face=mesh; mesh.sharedMesh=head; }
                    else if(part.name.EndsWith("_HeadArmorModel")) mesh.sharedMesh=hair;
                    else if(part.name.StartsWith("Eye") && !part.name.StartsWith("Eyebrow")) mesh.sharedMesh=eyes;
                    else if(part.name.StartsWith("Mouth")) mesh.sharedMesh=mouth;
                }
                if(!accessory || !face) return;
                var feature=new GameObject(accessory.name) { layer=face.gameObject.layer };
                feature.transform.SetParent(socket,false);
                feature.transform.localRotation=face.transform.localRotation;
                feature.AddComponent<MeshFilter>().sharedMesh=accessory;
                feature.AddComponent<MeshRenderer>().sharedMaterial=face.GetComponent<MeshRenderer>().sharedMaterial;
            }
        }

        public Commander[] commanders=Array.Empty<Commander>();
        public Commander Find(string region) => Array.Find(commanders,c=>c.region==region);
    }
}
