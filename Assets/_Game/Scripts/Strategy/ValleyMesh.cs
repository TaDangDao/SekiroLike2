#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // Local, vertex-coloured geometry lets many details share a single draw.
    internal sealed class ValleyMesh
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<int> indices = new List<int>();
        readonly List<Color32> colors = new List<Color32>();
        readonly System.Random random;
        readonly List<Vector2> slotIndices = new();
        public bool Distant { get; set; }

        // Each vertex carries the local cell number so a whole block stays one draw.
        public void Append(ValleyMesh tile, Vector3 offset, int slot)
        {
            var unique = new Dictionary<(Vector3,Color32),int>();
            for(int i=0;i<tile.points.Count;i++)
            {
                var key=(tile.points[i],tile.colors[i]);
                if(!unique.TryGetValue(key,out int index))
                {
                    index=points.Count;
                    unique.Add(key,index);
                    points.Add(tile.points[i]+offset);
                    colors.Add(tile.colors[i]);
                    if (slot >= 0) slotIndices.Add(new Vector2(slot,0));
                }
                indices.Add(index);
            }
        }
        public ValleyMesh(int seed = 1) => random = new System.Random(seed);
        public float Range(float a, float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
        public bool Empty => points.Count == 0;
        static Color32 Paint(int rgb) => new Color32((byte)(rgb >> 16),(byte)(rgb >> 8),(byte)rgb,255);

        void Face(Vector3 a, Vector3 b, Vector3 c, Color32 color)
        {
            int i = points.Count;
            points.Add(a); points.Add(b); points.Add(c);
            colors.Add(color); colors.Add(color); colors.Add(color);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, int rgb) => Face(a,b,c,Paint(rgb));

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int rgb)
        {
            Face(a,b,c,Paint(rgb));
            Face(c,d,a,Paint(rgb));
        }

        public void Box(float x,float y,float z,float w,float h,float depth,int color)
        {
            var a = new Vector3(x-w/2,y,z-depth/2);
            var b = a + Vector3.right*w;
            var c = b + Vector3.forward*depth;
            var d = a + Vector3.forward*depth;
            var t = Vector3.up*h;
            Quad(a,b,b+t,a+t,color);
            Quad(b,c,c+t,b+t,color);
            Quad(c,d,d+t,c+t,color);
            Quad(d,a,a+t,d+t,color);
            Quad(a+t,b+t,c+t,d+t,color);
        }

        static Vector3 Radial(int i, int n, float radius, float y)
        {
            float a = i*2*Mathf.PI/n;
            return new Vector3(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius);
        }

        public void Shadow(float x,float z,float w,float depth,float y = .025f)
        {
            var center = new Vector3(x,y,z);
            int sides = Distant ? 6 : 12;
            for(int i=0;i<sides;i++)
            {
                var a = Radial(i,sides,w,0);
                var b = Radial(i+1,sides,w,0);
                a.z *= depth/w;
                b.z *= depth/w;
                Face(center,center+a,center+b,new Color32(17,39,38,93));
            }
        }

        public void Tuft(float x,float z,float radius,int rgb)
        {
            if (Distant) return;
            var p=new Vector3(x,0,z);
            var a=p-Vector3.right*radius;
            var b=p+Vector3.right*radius;
            var c=p+Vector3.forward*radius;
            var point=p+Vector3.up*(radius*1.5f);
            Face(a,b,point,Paint(rgb));
            Face(a,c,point,Paint(rgb));
            Face(b,c,point,Paint(rgb));
        }

        public void Crown(Vector3 basePoint,float r,float height,int color,float tip=.32f)
        {
            int count = Distant ? 5 : 7;
            for (int i=0;i<count;i++)
            {
                var a = basePoint + Radial(i,count,r,0);
                var b = basePoint + Radial(i+1,count,r,0);
                var c = basePoint + Radial(i+1,count,r*tip,height);
                var d = basePoint + Radial(i,count,r*tip,height);
                Quad(a,b,c,d,color);
                Face(c,d,basePoint + Vector3.up*(height*1.12f),Paint(color));
            }
        }

        // A broad, irregular crown and a shaded underside keep deciduous trees
        // distinct from the angular rock formations at the overhead camera angle.
        void Foliage(Vector3 point,float radius,int leaf)
        {
            const int n=7;
            var lit=Paint(leaf);
            var shade=Color32.Lerp(lit,new Color32(25,45,37,255),.34f);
            var light=Color32.Lerp(lit,new Color32(255,240,152,255),.19f);
            var top=point+new Vector3(-.18f,.91f,.04f)*radius;
            for (int i=0;i<n;i++)
            {
                var a=point+Radial(i,n,radius,0);
                var b=point+Radial(i+1,n,radius,0);
                var c=point+Radial(i,n,radius*.71f,.58f*radius);
                var d=point+Radial(i+1,n,radius*.71f,.58f*radius);
                Face(a,b,point-Vector3.up*(.68f*radius),shade);
                Face(a,c,b,lit);
                Face(b,c,d,lit);
                Face(c,d,top,light);
            }
        }

        public void Tree(float x,float z,float size,bool pine,int leaf)
        {
            Shadow(x+size*.65f,z+size*.46f,size*1.21f,size*.91f);
            Box(x,0,z,.27f*size,1.95f*size,.27f*size,0x633E29);
            var p = new Vector3(x,0,z);
            if (Distant)
            {
                // Consume the same random numbers so both LODs have matching tree positions.
                if (!pine) for (int i=0;i<4;i++) Range(1.57f,1.97f);
                if (pine)
                {
                    Crown(p+Vector3.up*(size*.78f),size*.96f,size*1.63f,0x205543,.09f);
                    Crown(p+Vector3.up*(size*1.67f),size*.71f,size*1.49f,0x45854D,.07f);
                }
                else Foliage(p+Vector3.up*(size*1.9f),size*1.21f,leaf);
                return;
            }
            if (pine)
            {
                Crown(p+Vector3.up*(size*.78f),size*.96f,size*1.24f,0x164843,.06f);
                Crown(p+Vector3.up*(size*1.49f),size*.77f,size*1.2f,0x27654B,.06f);
                Crown(p+Vector3.up*(size*2.16f),size*.55f,size*1.12f,0x45854D,.05f);
            }
            else
            {
                for(int i=0;i<4;i++)
                    Foliage(p+Radial(i,4,.54f*size,Range(1.57f,1.97f)*size),size*.73f,leaf);
                Foliage(p+Vector3.up*(size*2.28f),size*.82f,leaf);
            }
        }

        public Mesh Bake(string name)
        {
            var m = new Mesh { name = name };
            if(points.Count>65535) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(points);
            m.SetColors(colors);
            m.SetTriangles(indices,0);
            if (slotIndices.Count > 0) m.SetUVs(0,slotIndices);
            return m;
        }
    }
}
#endif
