using System.Collections.Generic;
using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Strategy
{
    internal sealed class BattlefieldObjectives
    {
        internal sealed class Outpost
        {
            public Vector3 point;
            public ResourceKind resource;
            public string label;
            public float progress;
            public float income;
            public Renderer flagRenderer;
            public Renderer ringRenderer;
            public Transform flagTransform;
            public MaterialPropertyBlock block;
        }

        readonly List<Outpost> posts = new List<Outpost>(3);
        Material shared;
        readonly List<GameObject> visuals = new List<GameObject>();
        public IReadOnlyList<Outpost> Posts => posts;
        public const float HoldTime = 8f;
        public float Capture { get; private set; }
        public int Occupying { get; private set; }

        public BattlefieldObjectives(Vector3 home, Transform boardRoot = null)
        {
            posts.Add(new Outpost { point = home + new Vector3(-22f, 0.08f, 7f), resource = ResourceKind.Wood, label = "Rừng" });
            posts.Add(new Outpost { point = home + new Vector3(15f, 0.08f, -13f), resource = ResourceKind.Stone, label = "Mỏ đá" });
            posts.Add(new Outpost { point = home + new Vector3(-17f, 0.08f, -18f), resource = ResourceKind.Gold, label = "Mỏ vàng" });
            if (boardRoot != null)
            {
                BuildVisuals(boardRoot);
            }
        }

        void BuildVisuals(Transform boardRoot)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Standard");
            shared = new Material(shader) { name = "MAT_OutpostMarker" };
            int layer = boardRoot.gameObject.layer;

            foreach (var post in posts)
            {
                var root = new GameObject("Outpost_" + post.label);
                root.transform.SetParent(boardRoot, false);
                root.transform.position = post.point + Vector3.up * 0.76f;
                root.layer = layer;
                visuals.Add(root);

                var baseDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                baseDisc.name = "CaptureRing";
                Object.Destroy(baseDisc.GetComponent<Collider>());
                baseDisc.transform.SetParent(root.transform, false);
                baseDisc.transform.localPosition = new Vector3(0f, 0.1f, 0f);
                baseDisc.transform.localScale = new Vector3(1.42f, 0.05f, 1.42f);
                baseDisc.layer = layer;
                post.ringRenderer = baseDisc.GetComponent<Renderer>();
                post.ringRenderer.sharedMaterial = shared;

                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = "Pole";
                Object.Destroy(pole.GetComponent<Collider>());
                pole.transform.SetParent(root.transform, false);
                pole.transform.localPosition = new Vector3(0f, 1.9f, 0f);
                pole.transform.localScale = new Vector3(0.18f, 1.9f, 0.18f);
                pole.layer = layer;
                var poleRenderer = pole.GetComponent<Renderer>();
                poleRenderer.sharedMaterial = shared;
                var wood = new MaterialPropertyBlock();
                wood.SetColor("_BaseColor",new Color(.22f,.099f,.035f));
                poleRenderer.SetPropertyBlock(wood);

                var flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
                flag.name = "Banner";
                Object.Destroy(flag.GetComponent<Collider>());
                flag.transform.SetParent(root.transform, false);
                flag.transform.localPosition = new Vector3(0.65f, 1.1f, 0f);
                flag.transform.localScale = new Vector3(1.2f, 0.75f, 0.12f);
                flag.layer = layer;
                post.flagRenderer = flag.GetComponent<Renderer>();
                post.flagRenderer.sharedMaterial = shared;
                post.flagTransform = flag.transform;
                post.block = new MaterialPropertyBlock();
                RefreshPostVisual(post);
            }
        }

        static void RefreshPostVisual(Outpost post)
        {
            if (post.flagRenderer == null || post.block == null) return;
            Color color = post.progress >= 1f
                ? new Color(0.24f, 0.9f, 0.66f, 1f)
                : post.progress > 0.05f
                    ? new Color(1f, 0.8f, 0.28f, 1f)
                    : new Color(0.92f, 0.53f, 0.09f, 1f);
            post.block.SetColor("_BaseColor", color);
            post.block.SetColor("_Color", color);
            post.flagRenderer.SetPropertyBlock(post.block);
            post.block.SetColor("_BaseColor", Color.Lerp(color,Color.black,.56f));
            post.ringRenderer?.SetPropertyBlock(post.block);
            if (post.flagTransform != null)
            {
                post.flagTransform.localPosition = new Vector3(0.65f, Mathf.Lerp(2.1f, 3.3f, post.progress), 0f);
            }
        }

        public void ResetSiege()
        {
            Capture = 0f;
            Occupying = 0;
        }

        public bool Tick(float delta, IReadOnlyList<ArmyUnitAI> allies, IReadOnlyList<ArmyUnitAI> enemies,
            ResourceWallet wallet, Vector3 gate, int required, bool conquered, BuildingController enemyKeep = null)
        {
            foreach (var post in posts)
            {
                int friendly = Nearby(allies, post.point, 5f);
                int hostile = Nearby(enemies, post.point, 5f);
                float before = post.progress;
                post.progress = Mathf.Clamp01(post.progress + Mathf.Clamp(friendly - hostile, -1, 1) * delta / 4f);
                if (post.progress != before) RefreshPostVisual(post);
                if (post.progress < 1f) continue;
                post.income += delta;
                while (post.income >= 1f)
                {
                    wallet.Add(post.resource, 3);
                    post.income -= 1f;
                }
            }

            if (conquered) return false;
            if (enemyKeep != null && !enemyKeep.IsAlive)
            {
                Capture = 1f;
                return true;
            }

            Occupying = Nearby(allies, gate, 7.5f);
            bool holding = Occupying >= required && Nearby(enemies, gate, 7.5f) == 0;
            Capture = Mathf.Clamp01(Capture + (holding ? 1f : -0.6f) * delta / HoldTime);
            return Capture >= 1f;
        }

        public void Dispose()
        {
            for (int i = 0; i < visuals.Count; i++)
            {
                if (visuals[i] != null) Object.Destroy(visuals[i]);
            }

            visuals.Clear();
            if (shared != null) Object.Destroy(shared);
        }

        static int Nearby(IReadOnlyList<ArmyUnitAI> units, Vector3 point, float radius)
        {
            int count = 0;
            float sqr = radius * radius;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (unit != null && unit.Alive && (unit.transform.position - point).sqrMagnitude < sqr) count++;
            }

            return count;
        }
    }
}
