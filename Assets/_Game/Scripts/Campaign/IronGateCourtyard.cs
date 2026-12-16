using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SekiroLike.Campaign
{
    internal sealed class IronGateCourtyard
    {
        public static void SetLighting(Camera view, DuelArena setting)
        {
            var cycle = Object.FindFirstObjectByType<SekiroLike.Environment.DayNightCycle>();
            if (cycle != null) cycle.enabled = false;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 11;
            RenderSettings.fogEndDistance = 46;
            RenderSettings.fogColor = setting ? setting.sky.GetColor("_Horizon") : new Color32(250, 194, 148, 255);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = setting ? setting.ambient : new Color32(169, 177, 201, 255);
            view.clearFlags = setting ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            if (setting) RenderSettings.skybox = setting.sky;
            view.backgroundColor = RenderSettings.fogColor;
            var sun = RenderSettings.sun;
            if (sun == null || sun.type != LightType.Directional)
            {
                foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (light.type == LightType.Directional) { sun = light; break; }
            }
            if (sun != null)
            {
                sun.transform.rotation = setting ? Quaternion.Euler(setting.sunAngles) : Quaternion.Euler(42, -52, 0);
                sun.color = setting ? setting.sunlight : new Color32(255, 221, 182, 255);
                sun.intensity = setting ? setting.intensity : 1.4f;
                sun.shadows = GameGraphics.Shadows;
            }
        }

#if UNITY_EDITOR
        readonly Transform transform;
        public IronGateCourtyard(Transform root) => transform = root;
        readonly Dictionary<Color32, List<CombineInstance>> batches = new Dictionary<Color32, List<CombineInstance>>();

        readonly System.Random random = new System.Random(795);
        Mesh cube, crown;
        static readonly Color32 Slate = new Color32(43, 49, 60, 255);
        static readonly Color32 Red = new Color32(176, 52, 29, 255);
        static readonly Color32 Gold = new Color32(254, 180, 73, 255);
        static readonly Color32 Timber = new Color32(64, 37, 34, 255);

        static Mesh Shape(PrimitiveType type)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.SetActive(false);
            var mesh = obj.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(obj);
            return mesh;
        }

        void Part(Color32 color, Vector3 point, Vector3 size, float yaw = 0, bool foliage = false, float slope = 0)
        {
            if (!batches.TryGetValue(color, out var parts))
                batches.Add(color, parts = new List<CombineInstance>());
            parts.Add(new CombineInstance { mesh = foliage ? crown : cube,
                transform = Matrix4x4.TRS(point, Quaternion.Euler(0, yaw, slope), size) });
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        public void BuildMapGate(int layer)
        {
            transform.localPosition = new Vector3(0, 0.75f, 4.5f);
            transform.gameObject.layer = layer;
            cube = Shape(PrimitiveType.Cube);
            Gate(0);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(Slate, new Vector3(side * 7, 1, 0), new Vector3(6, 2, 1.2f));
                Part(Red, new Vector3(side * 7, 2.2f, 0), new Vector3(6.4f, 0.4f, 1.5f));
                Lantern(new Vector3(side * 5, 0, -3));
            }
            Bake();
        }

        public void Build()
        {
            cube = Shape(PrimitiveType.Cube);
            crown = Canopy();
            // Floor uses the existing plateau collider.
            Part(Slate, new Vector3(0, 0.008f, 0), new Vector3(31, 0.012f, 31));
            for (int i = -7; i <= 7; i++)
            for (int j = -7; j <= 7; j++)
            {
                int value = 122 + (random.Next(15) / 5) * 5;
                Part(new Color32((byte)value, (byte)(value + 3), (byte)(value + 9), 255),
                    new Vector3(i * 2, 0.022f, j * 2), new Vector3(1.978f, 0.016f, 1.978f));
            }

            for (int i = 0; i < 48; i++)
            {
                float yaw = i * 7.5f;
                var outward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                Part(Gold, outward * 7.7f + Vector3.up * 0.034f, new Vector3(1.03f, 0.005f, 0.07f), yaw);
                Part(Slate, outward * 8 + Vector3.up * 0.034f, new Vector3(1.08f, 0.005f, 0.16f), yaw);
                var p = outward * 14;
                Part(Slate, p + Vector3.up * 0.45f, new Vector3(1.9f, 0.9f, 0.5f), yaw);
                Part(Red, p + Vector3.up * 1.05f, new Vector3(1.91f, 0.19f, 0.57f), yaw);
                if (i % 3 == 0) Lantern(p);
                if (i % 12 != 0 && i % 2 == 0) Maple(outward * Range(16, 21));
                Part(new Color32(82, 95, 112, 255), outward * Range(30, 39),
                    new Vector3(12, Range(13, 32), 10), yaw, true);
            }
            AddEdges(transform);
            Gate(13);
            Gate(-13);
            for (int i = 0; i < 260; i++)
            {
                var point = Quaternion.Euler(0, Range(0, 360), 0) * Vector3.forward * Range(6, 14);
                Part(i % 3 == 0 ? Gold : Red, point + Vector3.up * 0.045f, new Vector3(0.08f, 0.009f, 0.15f), Range(0, 180));
            }
            Bake();
            Object.DestroyImmediate(crown);
        }

        internal static void AddEdges(Transform transform)
        {
            for (int side = 0; side < 12; side++)
            {
                float yaw = side * 30;
                var wall = new GameObject("Courtyard edge");
                wall.transform.SetParent(transform, false);
                wall.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                wall.transform.localPosition = wall.transform.forward * 14 + Vector3.up;
                wall.AddComponent<BoxCollider>().size = new Vector3(7.6f, 3, 0.5f);
            }
        }

        // Low-poly ellipsoid source shared by the foliage and mountains.
        static Mesh Canopy()
        {
            const int slices = 10, rings = 6;
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            for (int row = 0; row <= rings; row++)
            {
                float t = Mathf.PI * row / rings;
                for (int col = 0; col < slices; col++)
                {
                    float a = 2 * Mathf.PI * col / slices;
                    vertices.Add(.5f * new Vector3(Mathf.Sin(t)*Mathf.Cos(a), Mathf.Cos(t), Mathf.Sin(t)*Mathf.Sin(a)));
                    if (row == rings) continue;
                    int i = row * slices + col, j = row * slices + (col+1)%slices;
                    if (row != 0) indices.AddRange(new[] { i,j,i+slices });
                    if (row != rings-1) indices.AddRange(new[] { j,j+slices,i+slices });
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            return mesh;
        }

        void Lantern(Vector3 p)
        {
            Part(Timber, p + Vector3.up, new Vector3(0.32f, 2, 0.32f));
            Part(Gold, p + Vector3.up * 2, new Vector3(0.48f, 0.72f, 0.48f));
            Part(Slate, p + Vector3.up * 2.42f, new Vector3(0.81f, 0.16f, 0.81f));
            Part(Slate, p + Vector3.up * 2.57f, new Vector3(0.43f, 0.18f, 0.43f));
        }

        void Gate(float z)
        {
            foreach (int side in new[] { -1, 1 })
            {
                var p = new Vector3(side * 3.45f, 0, z);
                Part(Red, p + Vector3.up * 3.7f, new Vector3(0.64f, 7.4f, 0.7f));
                Part(Slate, p + Vector3.up, new Vector3(0.82f, 2, 0.84f));
                Part(Gold, p + Vector3.up * 2, new Vector3(0.77f, 0.14f, 0.79f));
                Part(Slate, new Vector3(side * 5.35f, 7.72f, z), new Vector3(2, 0.44f, 1.12f), 0, false, side * 13);
                var banner = new Vector3(side * 5.75f, 3.75f, z - Mathf.Sign(z));
                Part(Timber, banner - Vector3.up, new Vector3(0.09f, 5.9f, 0.1f));
                Part(Red, banner, new Vector3(1.28f, 3.7f, 0.05f));
                Part(Gold, banner + Vector3.up * 0.55f, new Vector3(0.58f, 0.58f, 0.07f), 0, false, 45);
                Part(Gold, banner - Vector3.up * 1.6f, new Vector3(1.28f, 0.1f, 0.07f));
            }
            Part(Red, new Vector3(0, 5.75f, z), new Vector3(10, 0.38f, 0.48f));
            Part(Red, new Vector3(0, 7.06f, z), new Vector3(10, 0.45f, 0.79f));
            Part(Slate, new Vector3(0, 7.5f, z), new Vector3(9, 0.44f, 1.12f));
            Part(Timber, new Vector3(0, 6.41f, z), new Vector3(1.2f, 1.5f, 0.65f));
            Part(Gold, new Vector3(0, 6.41f, z), new Vector3(0.45f, 0.45f, 0.7f), 0, false, 45);
        }

        void Maple(Vector3 p)
        {
            float h = Range(4.5f, 8);
            Part(Timber, p + Vector3.up * h / 2, new Vector3(0.45f, h, 0.46f));
            for (int i = -2; i <= 2; i++)
            {
                var end = p + new Vector3(i * 1.36f, h - Mathf.Abs(i) + Range(-0.5f, 1), Range(-1.7f, 1.7f));
                var branch = end - (p + Vector3.up * 2);
                Part(Timber, end - branch / 2, new Vector3(0.23f, branch.magnitude, 0.22f),
                    0, false, -Mathf.Atan2(branch.x, branch.y) * Mathf.Rad2Deg);
                Part(i % 2 == 0 ? new Color32(182, 54, 25, 255) : new Color32(234, 112, 34, 255),
                    end, new Vector3(4, 2, 4), 0, true);
            }
        }

        void Bake()
        {
            var source = Resources.Load<Material>("CampaignHero");
            foreach (var pair in batches)
            {
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(pair.Value.ToArray());
                var mat = new Material(source) { mainTexture = null, color = pair.Key };
                mat.SetFloat("_Smoothness", 0.18f);
                var obj = new GameObject("Courtyard " + ColorUtility.ToHtmlStringRGB(pair.Key));
                obj.transform.SetParent(transform, false);
                obj.layer = transform.gameObject.layer;
                string id = transform.name + ColorUtility.ToHtmlStringRGB(pair.Key);
                obj.AddComponent<MeshFilter>().sharedMesh = Strategy.ValleyBaker.Save(mesh,id);
                var renderer = obj.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = Strategy.ValleyBaker.Save(mat,id);
                if (pair.Key.Equals(new Color32(82,95,112,255)) || pair.Key.r >= 122 && pair.Key.r <= 132)
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            batches.Clear();
        }
#endif
    }
}
