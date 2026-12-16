#if UNITY_EDITOR
using UnityEngine;

namespace SekiroLike.Strategy
{
    // Roads, scenery and the terrain texture use metres relative to the town hall.
    internal sealed class ValleyLandscape
    {
        readonly Vector4[] paths = new Vector4[32];
        readonly Vector2 gate, center;
        int count;
        static readonly int[] Leaves = { 0x36733F,0x509647,0x78AC39,0x427D32,0x99B636 };
        static readonly int[] Blossom = { 0xF69DA1,0xFFCCD1,0xEB747B };
        static readonly int[] Maple = { 0xCA522A,0xE98B28,0xBA3926 };
        static readonly int[] Stone = { 0x7B807F,0x95958C,0xACA996,0x626D73 };
        static readonly Vector2[] Posts = { new(-22,7), new(15,-13), new(-17,-18) };
        static float River(float z) => -15 + 2.5f*Mathf.Sin(z*.18f) + 1.3f*Mathf.Sin(z*.36f);

        public ValleyLandscape(Vector2 gate,Vector2 center)
        {
            this.gate = gate;
            this.center = center;
            Road(Vector2.zero, new(-6,-3.46f), new(-11,-10), new(-22,-10), new(-29,-15), gate+new Vector2(0,8),gate);
            Road(new(-22,-10),new(-21,-15),Posts[2]);
            Road(new(-6,-3.46f), new(-7,5),new(-17,5),Posts[0],new(-30,6),new(-43,17),new(-56,16));
            Road(Vector2.zero, new(4,-8), new(11,-10),Posts[1],new(18,-20),new(29,-31),new(53,-33));
            Road(new(-7,5),new(-3,7),new(2,8), new(6,12),new(14,13), new(23,10),new(34,16),new(53,15));
            Road(new(-29,-15),new(-34,-10),new(-30,6));
            Road(new(4,-8),new(0,-16),new(1,-29),new(-7,-54));
        }

        void Road(params Vector2[] points)
        {
            for(int i=1;i<points.Length;i++)
            {
                var a=points[i-1];
                var b=points[i];
                paths[count++] = new Vector4(a.x,a.y,b.x,b.y);
            }
        }

        public void Bind(Material paint)
        {
            paint.SetInt("_PathCount",count);
            paint.SetVectorArray("_Paths",paths);
        }

        bool NearRoad(Vector2 p)
        {
            for(int i=0;i<count;i++)
            {
                var s=paths[i];
                var d=p-new Vector2(s.x,s.y);
                var v=new Vector2(s.z-s.x,s.w-s.y);
                if((d-v*Mathf.Clamp01(Vector2.Dot(d,v)/v.sqrMagnitude)).sqrMagnitude<2.56f) return true;
            }
            return false;
        }

        static int Pick(ValleyMesh m,int[] colors) => colors[Mathf.Min((int)m.Range(0,colors.Length),colors.Length-1)];

        public ValleyMesh Landmarks()
        {
            var m=new ValleyMesh();
            ValleyArchitecture.Bridge(m,new Vector3(River(5),0,5));
            ValleyArchitecture.Bridge(m,new Vector3(River(-10),0,-10));
            ValleyArchitecture.Pier(m,-56,16,-1);
            ValleyArchitecture.Pier(m,53,15,1);
            ValleyArchitecture.Pier(m,53,-33,1);
            var grove=Posts[0];
            for(int i=0;i<5;i++)
                m.Box(grove.x-2,.05f+.33f*(i/3),grove.y+(i%3)*.44f,2.6f,.34f,.38f,0x975429);
            for(int i=1;i<Posts.Length;i++)
            {
                var p=Posts[i];
                for(int j=0;j<13;j++)
                {
                    float x=p.x+(i==1?1:-1)*m.Range(1.4f,3.7f);
                    float z=p.y+m.Range(-1.35f,2.1f);
                    float size=m.Range(.43f,1.07f);
                    m.Shadow(x+.27f,z,size,size*.9f);
                    m.Crown(new Vector3(x,0,z),size,size*m.Range(.9f,2.1f),
                        i==2 && j%3==1 ? 0xFFB619 : Pick(m,Stone),.47f);
                }
            }
            return m;
        }

        public ValleyMesh Scatter(Vector2 pos,int index,bool crag,out Color32 data,bool distant=false)
        {
            var m=new ValleyMesh(7907+index*13) { Distant=distant };
            float density=Mathf.PerlinNoise(32+pos.x*.058f,19+pos.y*.058f);
            bool orchard=pos.y>4 && pos.y<16 && Mathf.Abs(pos.x)<14;
            bool farm=pos.y>5 && pos.y<19 && pos.x>9 && pos.x<30 || pos.y<-9 && pos.y>-21 && pos.x>-10 && pos.x<8;
            bool forest=!farm && (density>.53f || Mathf.Abs(pos.x)>42 || pos.y>20 || pos.y<-36);
            data=new Color32(0,(byte)(forest?255:0),(byte)(farm && !crag?255:0),255);
            if(crag)
            {
                for(int i=0;i<10;i++)
                {
                    float x=m.Range(-1.6f,1.6f),z=m.Range(-1.5f,1.5f),r=m.Range(.62f,1.52f);
                    m.Shadow(x+.42f,z+.35f,r*1.23f,r);
                    m.Crown(new Vector3(x,0,z),r,m.Range(.81f,2.69f),Pick(m,Stone),.39f);
                }
                return m;
            }
            int trees=forest?9:orchard?5:3;
            for(int i=0;i<trees+15;i++)
            {
                float x=m.Range(-2.82f,2.82f),z=m.Range(-2.75f,2.75f);
                if(Mathf.Abs(x)*.5f+Mathf.Abs(z)*.866f>2.93f) continue;
                var p=pos+new Vector2(x,z);
                var offset=p-center;
                if(Mathf.Abs(offset.x)>54.6f || Mathf.Abs(offset.y)>41.8f ||
                   Mathf.Abs(offset.x)+Mathf.Abs(offset.y)*.74f>77) continue;
                if(Mathf.Abs(p.x-gate.x)<10.8f && Mathf.Abs(p.y-gate.y-4.5f)<7.6f) continue;
                if(Mathf.Abs(p.x-River(p.y))<2.12f || NearRoad(p) || p.sqrMagnitude<22 ||
                   farm && Mathf.Abs(x)<2.6f && Mathf.Abs(z)<2.21f) continue;
                if(i>=trees)
                {
                    int color=i%6==0 ? 0xFFF1A0 : i%2==0 ? 0xC3D963 : 0x719E37;
                    float size=m.Range(.07f,.19f);
                    m.Tuft(x,z,size,color);
                    continue;
                }
                if((p-gate).sqrMagnitude<72 || (p-gate-new Vector2(0,8)).sqrMagnitude<20 ||
                   (p-new Vector2(9,-3)).sqrMagnitude<41 || (p-new Vector2(6,12)).sqrMagnitude<11 ||
                   (p-new Vector2(-3,7)).sqrMagnitude<10 || (p-Posts[0]).sqrMagnitude<7 ||
                   (p-Posts[1]).sqrMagnitude<11 || (p-Posts[2]).sqrMagnitude<11) continue;
                if(!forest && !orchard && m.Range(0,1)<.65f)
                {
                    float r=m.Range(.17f,.47f);
                    m.Shadow(x+.1f,z,r,r*.81f);
                    m.Crown(new Vector3(x,0,z),r,r*.87f,Pick(m,Stone),.5f);
                    continue;
                }
                bool red=density<.37f || index%17==0;
                bool pine=!orchard && !red && density>.56f;
                int leaf=Pick(m,orchard ? Blossom : red ? Maple : Leaves);
                m.Tree(x,z,m.Range(.59f,forest?1.12f:.94f),pine,leaf);
            }
            return m;
        }
    }
}
#endif
