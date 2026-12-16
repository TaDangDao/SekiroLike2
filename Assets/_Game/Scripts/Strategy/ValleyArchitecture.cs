#if UNITY_EDITOR
using UnityEngine;

namespace SekiroLike.Strategy
{
    internal static class ValleyArchitecture
    {
        const int Ink = 0x263548, Slate = 0x344E65, Ridge = 0x8FA3A7;
        const int Wood = 0x623529, Beam = 0x9F4927, Plaster = 0xFFF0C3, Gold = 0xFFBC42;

        // A hipped roof with swept corners, ridge ends and raised tile seams.
        internal static void Roof(ValleyMesh m,float x,float y,float z,float w,float d,float h,int tile)
        {
            for (int side=0;side<4;side++)
            {
                bool front = side%2==0;
                int sign = side < 2 ? 1 : -1;
                Vector3 Point(float u,float t)
                {
                    float dx = Mathf.Lerp(w/2,w*.21f,t);
                    float dz = Mathf.Lerp(d/2,.05f,t);
                    float rise = t*h + u*u*u*u*.52f*(1-t);
                    return new Vector3(x+(front ? dx*u : sign*dx),y+rise,z+(front ? sign*dz : dz*u));
                }
                const int n=12;
                for (int i=0;i<n;i++)
                {
                    float u = i*2f/n-1, v=(i+1)*2f/n-1;
                    var a=Point(u,0);
                    var b=Point(v,0);
                    var c=Point(v,1);
                    var e=Point(u,1);
                    m.Quad(a,b,c,e,i%4==0 ? Ink : tile);
                    m.Quad(a-Vector3.up*.16f,b-Vector3.up*.16f,b,a,Wood);
                    m.Quad(a,b,b+Vector3.up*.045f,a+Vector3.up*.045f,Ridge);
                    var lift=Vector3.up*.024f;
                    m.Quad(a+lift,Point(u+.023f,0)+lift,Point(u+.023f,1)+lift,e+lift,Slate);
                }
            }
            m.Box(x,y+h,z,w*.53f,.16f,.23f,Ridge);
            for(int s=-1;s<=1;s+=2) m.Box(x+s*w*.26f,y+h,z,.15f,.32f,.22f,Gold);
        }

        static void House(ValleyMesh m,float x,float y,float z,float size,int roof,int accent)
        {
            float depth=size*.69f;
            m.Box(x,y,z,size,1.74f,depth,Plaster);
            m.Box(x,y,z,size+.14f,.18f,depth+.17f,Wood);
            for(int i=-2;i<=2;i++)
            {
                float pos=x+i*size*.245f;
                m.Box(pos,y,z,.105f,1.73f,depth+.12f,Beam);
                if (i==2) break;
                m.Box(pos+size*.12f,y+.54f,z,size*.14f,.77f,depth+.02f,Ink);
                m.Box(pos+size*.12f,y+.58f,z,size*.035f,.69f,depth+.06f,Gold);
            }
            m.Box(x,y+.08f,z-depth*.5f,size*.19f,1.34f,.19f,Wood);
            m.Box(x,y+1.39f,z,size+.14f,.16f,depth+.2f,accent);
            Roof(m,x,y+1.69f,z,size+.97f,depth+.96f,size*.22f+.27f,roof);
        }

        static void Banner(ValleyMesh m,float x,float z,float h,int color)
        {
            m.Box(x,0,z,.085f,h,.085f,Wood);
            m.Box(x,h,z,.18f,.17f,.18f,Gold);
            m.Box(x+.36f,h-1.73f,z,.72f,1.63f,.08f,color);
            m.Box(x+.36f,h-.77f,z,.3f,.3f,.1f,Plaster);
            m.Box(x+.36f,h-1.59f,z,.72f,.08f,.1f,Gold);
        }

        public static ValleyMesh Building(BuildingKind kind,int level,bool enemy)
        {
            var m = new ValleyMesh();
            int accent = enemy ? 0xDE4220 : 0x168899;
            bool castle = kind==BuildingKind.TownHall;
            m.Shadow(.58f,.65f,castle ? 4.5f : 2.98f,castle ? 3.4f : 2.32f);
            if (kind==BuildingKind.GuardTower)
            {
                m.Crown(Vector3.zero,1.42f,.86f,0x686563,.8f);
                for(int i=0;i<4;i++)
                    m.Box(i%2==0 ? -.7f:.7f,.65f,i<2 ? -.7f:.7f,.21f,2.88f,.21f,Wood);
                m.Box(0,1.2f,0,1.85f,.19f,1.87f,Beam);
                m.Box(0,2.43f,0,2.27f,.21f,2.27f,Wood);
                House(m,0,2.63f,0,1.9f,Slate,accent);
                if (level>0) House(m,0,4.58f,0,1.56f,Slate,accent);
                if (level>1) Banner(m,-1.68f,-.95f,5.5f,accent);
                Banner(m,1.03f,-.95f,3.5f+level,accent);
                return m;
            }
            if (kind==BuildingKind.Wall)
            {
                m.Box(0,0,0,5.6f,1.62f,1.15f,0x868074);
                m.Box(0,1.62f,0,5.9f,.29f,1.43f,Ink);
                for(int i=-2;i<=2;i++) m.Box(i*1.32f,0,0,.2f,1.9f,1.29f,Wood);
                return m;
            }

            if (castle)
            {
                m.Box(0,0,0,5.8f,.57f,4.45f,0x615956);
                for(int i=-3;i<=3;i++) m.Box(i*.81f,.05f,-2.21f,.76f,.4f,.18f,0x988D7A);
                for(int i=0;i<3;i++) m.Box(0,.19f*i,-2.7f+.21f*i,1.65f,.19f,.42f,0xB3A790);
                for(int i=0;i<3+level;i++)
                    House(m,0,.54f+i*2.06f,0,4.92f-i*(2.84f/(2+level)),Slate,accent);
                for(int side=-1;side<=1;side+=2)
                    Banner(m,side*2.62f,-2.2f,3.8f,accent);
                return m;
            }
            House(m,0,0,.46f,3.65f,kind==BuildingKind.Farm ? 0x995833 : Slate,accent);
            if(level>0) House(m,0,2f,.46f,2.45f,Slate,accent);
            if(level>1) Banner(m,-2.34f,.26f,4.45f,accent);
            if(kind==BuildingKind.Barracks)
            {
                Banner(m,-2.4f,-1.4f,3.7f,accent);
                Banner(m,1.74f,-1.4f,3.7f,accent);
                for(int i=0;i<7;i++) m.Box(-1.65f+i*.56f,0,-1.68f,.13f,1.27f,.13f,Beam);
            }
            else if(kind==BuildingKind.Farm)
            {
                m.Box(0,0,-1.87f,4.52f,.1f,1.85f,0x97653B);
                for(int i=-6;i<=6;i++)
                    m.Box(i*.34f,.12f,-1.87f,.26f,m.Range(.23f,.48f),1.65f,i%2==0 ? 0xFFC74A : 0xEB9E28);
            }
            else if(kind==BuildingKind.LumberMill)
                for(int i=0;i<5;i++) m.Box(-.5f,0,-1.18f-i*.34f,2.98f,.37f,.29f,0xBD743C);
            else for(int i=-2;i<=2;i++) m.Crown(new Vector3(i*.77f,0,-1.61f),.68f,m.Range(.52f,1.39f),0x878693);
            return m;
        }

        public static void Pier(ValleyMesh m,float x,float z,int side)
        {
            for (int i=0;i<=20;i++)
            {
                float board=x+side*i*.49f;
                m.Box(board,.12f,z,.46f,.17f,2.91f,i%2==0 ? 0xA0673D : 0xB57742);
                if(i%5!=0) continue;
                for(int k=-1;k<=1;k+=2)
                {
                    m.Box(board,0,z+k*1.39f,.23f,1,.23f,Wood);
                    m.Box(board,.74f,z+k*1.39f,.26f,.12f,.26f,0xEDD394);
                }
            }
            m.Box(x+side*2,.31f,z+.7f,.92f,.87f,.92f,Beam);
            m.Box(x+side*3,.31f,z+.7f,.92f,.87f,.92f,Wood);
            // Moored sailboat
            x+=side*9;
            z-=3.45f;
            m.Shadow(x+.5f,z,2.9f,1.13f);
            for(int i=-6;i<=6;i++)
            {
                float t=i*i/36f;
                m.Box(x+i*.43f,.08f+t*.37f,z,.46f,.55f,2-.99f*t,Wood);
                m.Box(x+i*.43f,.63f+t*.37f,z,.46f,.1f,1.69f-.91f*t,0xC48044);
            }
            m.Box(x,.65f,z,.15f,4.33f,.15f,Wood);
            for(int i=0;i<6;i++)
            {
                float y=1.34f+i*.55f;
                float w=1.5f-i*.13f;
                float bend=Mathf.Sin(i*.6f)*.48f;
                m.Quad(new(x-w,y,z-bend),new(x+w,y,z-bend),new(x+w-.13f,y+.52f,z-bend),new(x-w+.13f,y+.52f,z-bend),Plaster);
            }
            m.Box(x+.53f,4.7f,z,1,.36f,.1f,0xC53C1C);
        }

        public static void Bridge(ValleyMesh m,Vector3 point)
        {
            for(int i=-9;i<=9;i++)
            {
                float x=point.x+i*.32f;
                float y=.08f+.25f*(1-i*i/81f);
                m.Box(x,y,point.z,.31f,.14f,2.54f,i%2==0 ? 0xAE6330 : 0xC77B41);
                for(int s=-1;s<=1;s+=2)
                {
                    float z=point.z+1.17f*s;
                    if (i%3==0)
                    {
                        m.Box(x,y,z,.17f,1f,.17f,0xBA3723);
                        m.Box(x,y+1,z,.2f,.13f,.2f,Gold);
                    }
                    m.Box(x,y+.74f,z,.35f,.14f,.16f,0xE64727);
                }
            }
        }
    }
}
#endif
