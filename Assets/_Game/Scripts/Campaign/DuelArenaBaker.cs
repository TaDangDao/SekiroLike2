#if UNITY_EDITOR
using SekiroLike.Strategy;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SekiroLike.Campaign
{
    // Terrain and architecture are generated only by the editor. Each backdrop uses
    // one coloured mesh, a sky material and optional particles.
    internal sealed partial class DuelArenaBaker
    {
        readonly ValleyMesh m;
        readonly DuelArena arena;
        readonly string id;
        Material surface;
        const int Ink=0x233048, Cedar=0x653731, Gold=0xF5B959, Ivory=0xFFF1CD;

        DuelArenaBaker(Transform root,int seed)
        {
            m = new ValleyMesh(seed);
            arena = root.gameObject.AddComponent<DuelArena>();
            id = root.name;
        }

        [MenuItem("SekiroLike/Duel/Bake regional arenas")]
        public static void Bake()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Exit Play Mode before baking.");
            foreach (var entry in Resources.Load<DuelPresentation>("DuelPresentation").introductions)
            {
                if (entry.region=="iron_gate") continue;
                string name=DuelArena.AssetName(entry.region);
                int seed=210;
                foreach(char c in entry.region) seed=unchecked(31*seed+c);
                ValleyBaker.Prefab(name,0,root=>new DuelArenaBaker(root,seed).Build(entry.region));
            }
        }

        static Color Paint(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        float R(float a,float b) => m.Range(a,b);
        static Vector3 Rad(float degrees,float radius,float y=0) =>
            Quaternion.Euler(0,degrees,0)*new Vector3(0,y,radius);
        static Vector3 Up(float y) => Vector3.up*y;

        T Store<T>(T asset,string suffix) where T:Object
        {
            var saved=ValleyBaker.Save(asset,id+suffix);
            AssetDatabase.SaveAssetIfDirty(saved);
            return saved;
        }

        void Build(string region)
        {
            var floor=arena.gameObject.AddComponent<BoxCollider>();
            floor.size=new Vector3(31,1,31);
            floor.center=Vector3.down*.5f;
            IronGateCourtyard.AddEdges(arena.transform);
            switch (region)
            {
                case "western_forest": Bamboo(); break;
                case "storm_highlands": Highlands(); break;
                case "frost_pass": Monastery(); break;
                case "desert_march": Canyon(); break;
                case "eastern_shoals": Harbour(); break;
                case "southern_coast": MoonTide(); break;
                default: throw new System.ArgumentException(region);
            }
            // Reuse coincident positions of the same colour. Normals come from the
            // face in the shader, so the hard edges survive vertex sharing.
            var compact=new ValleyMesh();
            compact.Append(m,Vector3.zero,-1);
            var mesh=Store(compact.Bake(id),"");
            arena.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=arena.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=surface;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }

        void Sky(int horizon,int zenith,int disc,Vector4 direction,int ambient,int light,float power,float azimuth)
        {
            var sky=new Material(Resources.Load<Shader>("DuelSky"));
            sky.SetColor("_Horizon",Paint(horizon));
            sky.SetColor("_Zenith",Paint(zenith));
            sky.SetColor("_Disc",Paint(disc));
            sky.SetVector("_Direction",direction);
            arena.sky=Store(sky,"Sky");
            arena.ambient=Paint(ambient);
            arena.sunlight=Paint(light);
            arena.intensity=power;
            arena.sunAngles=new Vector3(48,azimuth,0);
            var mat=new Material(Resources.Load<Shader>("DuelLandscape"));
            mat.SetColor("_Mist",Paint(horizon));
            surface=Store(mat,"");
        }

        void Weather(int tint,int rate,float height,float fall,float drift,float width,float stretch=1)
        {
            var go=new GameObject("Weather");
            go.transform.SetParent(arena.transform,false);
            go.transform.localPosition=new Vector3(-drift*.5f*height/fall,height,0);
            var system=go.AddComponent<ParticleSystem>();
            arena.weather=system;
            system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=system.main;
            main.loop=true;
            main.startLifetime=height/fall;
            main.startSpeed=0;
            main.startSize=new ParticleSystem.MinMaxCurve(width*.55f,width);
            var color=Paint(tint);
            color.a=.75f;
            main.startColor=color;
            main.maxParticles=480;
            main.prewarm=true;
            var shape=system.shape;
            shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=new Vector3(32,.05f,32);
            var velocity=system.velocityOverLifetime;
            velocity.enabled=true;
            velocity.x=drift;
            velocity.y=-fall;
            velocity.z=.25f;
            var emission=system.emission;
            emission.rateOverTime=rate;
            var renderer=go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=Store(new Material(Resources.Load<Shader>("DuelStroke")),"Drift");
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            if(stretch>1)
            {
                renderer.renderMode=ParticleSystemRenderMode.Stretch;
                renderer.velocityScale=0;
                renderer.lengthScale=stretch;
            }
        }

        // Radial strips match the collision perimeter even when the floor is a wooden pier.
        void Band(float radius,float width,float y,int color,float height=0,int n=72)
        {
            for(int i=0;i<n;i++)
            {
                float a=i*360f/n,b=(i+1)*360f/n;
                m.Quad(Rad(a,radius,y),Rad(a,radius+width,y+height),
                    Rad(b,radius+width,y+height),Rad(b,radius,y),color);
            }
        }

        void Floor(int color, int edge, int trim)
        {
            for(int i=0;i<72;i++)
                m.Triangle(Up(.014f),Rad(i*5,14.14f,.014f),Rad((i+1)*5,14.14f,.014f),color);
            Band(14,0,-.7f,edge,.71f,48);
            Band(13.7f,.67f,.032f,edge);
            Band(13.58f,.07f,.035f,trim);
            Band(14,0,0,edge,.43f,48);
            Band(13.95f,.28f,.43f,trim,0,48);
        }

        void Medallion(int petals,float radius,int line,int fill)
        {
            Band(radius,.065f,.042f,line);
            Band(radius+.22f,.035f,.042f,line);
            for(int i=0;i<petals;i++)
            {
                float angle=i*360f/petals;
                var top=Rad(angle,radius*.93f,.042f);
                var a=Rad(angle-118f/petals,radius*.37f,.042f);
                var b=Rad(angle+118f/petals,radius*.37f,.042f);
                var middle=Rad(angle,radius*.12f,.042f);
                m.Triangle(middle,a,top,fill);
                m.Triangle(middle,b,top,line);
            }
        }

        void Peaks(int rock, int cap,float height)
        {
            for(int i=0;i<32;i++)
            {
                var p=Rad(i*11.25f,R(42,66),-3);
                float h=R(.38f,1.1f)*height;
                float r=R(9,17);
                m.Crown(p,r,h,rock,.06f);
                if(cap!=0) m.Crown(p+Up(h*.68f),r*.38f,h*.42f,cap,.05f);
            }
        }

        void Scatter(int count,int a,int b,float len,float width,float minRadius=0)
        {
            for(int i=0;i<count;i++)
            {
                var p=Rad(R(0,360),Mathf.Sqrt(R(minRadius*minRadius,13.6f*13.6f)),R(.048f,.052f));
                float heading=R(0,360);
                var v=Rad(heading,R(.25f,1)*len);
                var u=Rad(heading+90,width);
                m.Quad(p-v,p+u,p+v,p-u,i%3==0?a:b);
            }
        }

        // A single large ground quad would interpolate far fog across the whole clearing.
        void Ground(int color)
        {
            for(int i=0;i<9;i++) Band(13+i*6,6,0,color);
        }

        void Shade(Vector3 p,float radius,int color)
        {
            var center=p+Up(.008f);
            for(int i=0;i<8;i++)
                m.Triangle(center,center+Rad(i*45,radius),center+Rad((i+1)*45,radius),color);
        }

        void Post(Vector3 p,float height,float size,int body,int band)
        {
            m.Box(p.x,p.y,p.z,size,height,size,body);
            m.Box(p.x,p.y+height*.76f,p.z,size*1.15f,.1f,size*1.15f,band);
            m.Box(p.x,p.y+height,p.z,size*1.25f,.12f,size*1.25f,band);
        }

        void Lantern(Vector3 p,int glow)
        {
            Post(p,1,.28f,Ink,Cedar);
            m.Box(p.x,p.y+1.1f,p.z,.48f,.55f,.48f,glow);
            m.Crown(p+Up(1.65f),.61f,.33f,Ink,.15f);
        }

        void Pagoda(float x,float z,int layers,int wall,int roof)
        {
            for(int i=0;i<layers;i++)
            {
                float w=7-i*.88f, y=i*3.6f;
                m.Box(x,y,z,w,3.2f,w,wall);
                for(int k=-2;k<=2;k++)
                {
                    m.Box(x+k*w*.21f,y+.66f,z,.67f,1.6f,w+.08f,Ink);
                    m.Box(x+k*w*.21f,y+.84f,z,.37f,1.21f,w+.14f,Gold);
                    m.Box(x,y+.66f,z+k*w*.21f,w+.08f,1.6f,.67f,Ink);
                }
                m.Box(x,y+2.68f,z,w+.92f,.27f,w+.92f,Cedar);
                ValleyArchitecture.Roof(m,x,y+2.92f,z,w+4,w+4,1.8f,roof);
            }
            m.Crown(new Vector3(x,layers*3.6f+1,z),.39f,2.8f,Gold,.03f);
        }
    }
}
#endif
