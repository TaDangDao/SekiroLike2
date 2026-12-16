#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using SekiroLike.Campaign;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SekiroLike.Strategy
{
    // Editor only. Read the authored campaign in a preview scene and keep asset GUIDs on rebake.
    public static class ValleyBaker
    {
        const string Root = "Assets/_Game/Strategy/Resources/Baked/";
        const string MeshRoot = "Assets/_Game/Strategy/BakedData/";
        const float Ground = 1.12f;
        static readonly string[] Regions = { "home_keep", "iron_gate", "storm_highlands", "frost_pass",
            "western_forest", "desert_march", "eastern_shoals", "southern_coast" };

        public static T Save<T>(T value,string id) where T : Object
        {
            string path = MeshRoot + id + (value is Material ? ".mat" : ".asset");
            value.name = id;
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(value,path);
                return value;
            }
            EditorUtility.CopySerialized(value,existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(value);
            return existing;
        }

        [MenuItem("SekiroLike/Bake battle environments")]
        public static void Bake()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new System.InvalidOperationException("Exit Play Mode before baking");
            Directory.CreateDirectory(MeshRoot);
            Directory.CreateDirectory(Root+"Buildings");
            Directory.CreateDirectory(Root+"Terrain");
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.OpenPreviewScene("Assets/_Game/Scenes/SekiroLike_StrategyCampaign.unity");
            try
            {
                CampaignGameFlowController flow = null;
                foreach (var go in scene.GetRootGameObjects())
                    if ((flow = go.GetComponentInChildren<CampaignGameFlowController>(true)) != null) break;
                if (!flow) throw new System.InvalidOperationException("Campaign references missing");
                int layer = flow.regionDetailRoot.layer;
                var paint = Save(new Material(Resources.Load<Shader>("ValleyModels")), "Valley");
                Prefab("Courtyard", 0, root => new IronGateCourtyard(root).Build());
                DuelArenaBaker.Bake();
                Prefab("Gate", layer, root => new IronGateCourtyard(Child(root,"Torii")).BuildMapGate(layer));
                Prefab("Valley", layer, root => MakeBoard(flow, root, paint));
                foreach (BuildingKind kind in System.Enum.GetValues(typeof(BuildingKind)))
                for (int level=0; level<3; level++)
                foreach (bool enemy in new[]{false,true})
                {
                    if (enemy && kind!=BuildingKind.GuardTower && kind!=BuildingKind.TownHall) continue;
                    string name = (enemy ? "Enemy" : "Player") + kind + level;
                    Prefab("Buildings/"+name, layer, root =>
                        Render(root, Save(ValleyArchitecture.Building(kind,level,enemy).Bake(name),name), paint));
                }
                AssetDatabase.SaveAssets();
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        internal static void Prefab(string name, int layer, System.Action<Transform> build)
        {
            var root = new GameObject(Path.GetFileName(name)) { layer=layer };
            try
            {
                build(root.transform);
                if (!PrefabUtility.SaveAsPrefabAsset(root,Root+name+".prefab"))
                    throw new System.InvalidOperationException("Failed to save "+name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static Transform Child(Transform parent, string name)
        {
            var child=new GameObject(name) { layer=parent.gameObject.layer };
            child.transform.SetParent(parent,false);
            return child.transform;
        }

        static MeshRenderer Render(Transform root, Mesh mesh, Material material)
        {
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=root.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=material;
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;
            return r;
        }

        static Vector2 Offset(Vector3 a,Vector3 b) => new Vector2(a.x-b.x,a.z-b.z);

        static void MakeBoard(CampaignGameFlowController flow, Transform root, Material paint)
        {
            var board=root.gameObject.AddComponent<ValleyBoard>();
            var map=flow.regionDetailMap;
            var home=flow.strategyCommandUI.buildings[0].transform.position;
            var gate=flow.strategyCommandUI.siege.transform.position;
            var first=System.Array.Find(map.buildSlots,s=>s!=null && s.mapCoordinate==Vector2Int.zero);
            Vector3 origin=first.transform.position;
            var center=new Vector3(origin.x+55.5f,Ground,origin.z+41.56922f);
            var landscape=new ValleyLandscape(Offset(gate,home),Offset(center,home));
            var overlay=Object.Instantiate(first.GetComponent<MeshFilter>().sharedMesh);
            var vertices=overlay.vertices;
            for(int i=0;i<vertices.Length;i++) vertices[i].y+=Ground+.055f-origin.y;
            overlay.vertices=vertices;
            overlay.RecalculateBounds();
            board.overlay=Save(overlay,"BuildOverlay");

            var blocked = new HashSet<Vector2Int>(map.obstacleCells);
            var colors = new Color32[ValleyBoard.Columns*ValleyBoard.Rows];
            var near=new ValleyMesh[ValleyBoard.Count];
            var far=new ValleyMesh[ValleyBoard.Count];
            foreach (var slot in map.buildSlots)
            {
                if (!slot) continue;
                var c=slot.mapCoordinate;
                int i=ValleyBoard.Index(c), bit=ValleyBoard.Bit(c), n=c.x+c.y*ValleyBoard.Columns;
                var p=slot.transform.position;
                p.y=Ground+.01f;
                var offset=Offset(p,home);
                bool crag=blocked.Contains(c);
                near[i] ??= new ValleyMesh();
                far[i] ??= new ValleyMesh();
                near[i].Append(landscape.Scatter(offset,n,crag,out colors[n]),p-home,bit);
                far[i].Append(landscape.Scatter(offset,n,crag,out _,true),p-home,bit);
            }
            for(int i=0;i<near.Length;i++)
            {
                if(near[i]==null || near[i].Empty) continue;
                var tile=Child(root,"Chunk "+i);
                board.near[i]=Save(near[i].Bake("Near"),"Grove"+i);
                board.far[i]=far[i].Empty ? board.near[i] : Save(far[i].Bake("Far"),"Distant"+i);
                Render(tile,board.near[i],paint);
                board.chunks[i]=tile.GetComponent<MeshFilter>();
            }
            var props=Child(root,"Landmarks");
            props.localPosition=Vector3.up*(Ground+.01f-home.y);
            Render(props,Save(landscape.Landmarks().Bake("Landmarks"),"Landmarks"),paint);
            var plane=new Mesh();
            plane.vertices=new Vector3[]{ new(-192,0,-144),new(-192,0,144),new(192,0,144),new(192,0,-144) };
            plane.uv=new Vector2[]{ new(-.5f,-.5f),new(-.5f,1.5f),new(1.5f,1.5f),new(1.5f,-.5f) };
            plane.triangles=new[]{0,1,2,0,2,3};
            var floor=Child(root,"Terrain");
            floor.localPosition=center-home;
            BakeTextures(landscape,colors,Offset(center,home),Offset(gate,home));
            var ground=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            ground.SetTexture("_BaseMap",Resources.Load<Texture2D>("Baked/Terrain/home_keep"));
            board.ground=Render(floor,Save(plane,"Terrain"),Save(ground,"Terrain"));
        }

        static void BakeTextures(ValleyLandscape landscape,Color32[] colors,Vector2 center,Vector2 gate)
        {
            var paint=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/Scripts/Editor/ValleyAtlas.shader"));
            var cells=new Texture2D(ValleyBoard.Columns,ValleyBoard.Rows,TextureFormat.RGBA32,false,true)
                { filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp };
            var old=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(2048,1536,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var output=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try
            {
                cells.SetPixels32(colors);
                cells.Apply();
                landscape.Bind(paint);
                paint.SetTexture("_Cells",cells);
                paint.SetVector("_Center",center);
                paint.SetVector("_Gate",new Vector4(gate.x,gate.y+4.5f,0,0));
                paint.SetVector("_Step",new Vector4(6,5.196152f,55.5f,41.56922f));
                foreach(string region in Regions)
                {
                    SetPalette(paint,region);
                    Graphics.Blit(Texture2D.whiteTexture,rt,paint);
                    RenderTexture.active=rt;
                    output.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
                    RenderTexture.active=old;
                    var path=Root+"Terrain/"+region+".png";
                    File.WriteAllBytes(path,output.EncodeToPNG());
                    AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                    var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                    importer.npotScale=TextureImporterNPOTScale.None;
                    importer.wrapMode=TextureWrapMode.Clamp;
                    importer.isReadable=false;
                    importer.mipmapEnabled=true;
                    importer.filterMode=FilterMode.Trilinear;
                    importer.textureCompression=TextureImporterCompression.Compressed;
                    importer.SaveAndReimport();
                }
            }
            finally
            {
                RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(output);
                Object.DestroyImmediate(cells);
                Object.DestroyImmediate(paint);
            }
        }

        static void SetPalette(Material paint,string region)
        {
            (int dark,int light)=region switch
            {
                "frost_pass" => (0x82AAC1,0xE5F1E3),
                "western_forest" => (0x286943,0x92C852),
                "desert_march" => (0xAE7135,0xF4D179),
                "storm_highlands" => (0x41686C,0x9AAA74),
                "southern_coast" => (0x679234,0xD9D66C),
                "eastern_shoals" => (0x398D70,0xAAD979),
                "iron_gate" => (0x896441,0xDCB658),
                _ => (0x4B892E,0xB7D95D)
            };
            Vector4 Tint(int rgb) => new Vector4(rgb>>16,rgb>>8&255,rgb&255,0)/255f;
            paint.SetVector("_Grass",Tint(dark));
            paint.SetVector("_LightGrass",Tint(light));
        }
    }
}
#endif
