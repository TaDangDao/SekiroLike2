using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static SekiroLike.UI.GameHud;

namespace SekiroLike.Strategy
{
    // One canvas mesh for both armies. It never intercepts mouse input.
    internal sealed class UnitHealthOverlay : Graphic
    {
        Camera view;
        IReadOnlyList<ArmyUnitAI> allies, enemies;

        public static UnitHealthOverlay Create(Transform parent, Camera camera,
            IReadOnlyList<ArmyUnitAI> allies, IReadOnlyList<ArmyUnitAI> enemies)
        {
            var root = new GameObject("Army HUD", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(parent, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var child = new GameObject("Health", typeof(RectTransform), typeof(CanvasRenderer));
            child.transform.SetParent(root.transform, false);
            var bars = child.AddComponent<UnitHealthOverlay>();
            bars.raycastTarget = false;
            bars.view = camera;
            bars.allies = allies;
            bars.enemies = enemies;
            var rect = bars.rectTransform;
            rect.anchorMin = rect.pivot = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return bars;
        }

        void LateUpdate() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            if (!view || allies == null || enemies == null) return;
            float scale = Scale;
            AddBars(vertices, allies, Jade, scale);
            AddBars(vertices, enemies, Red, scale);
        }

        void AddBars(VertexHelper vertices, IReadOnlyList<ArmyUnitAI> units, Color32 team, float scale)
        {
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (!unit || !unit.Alive) continue;
                var p = view.WorldToScreenPoint(unit.transform.position + Vector3.up * 4.2f);
                if (p.z <= 0 || p.x < -14 * scale || p.x > Screen.width + 14 * scale ||
                    p.y < -6 * scale || p.y > Screen.height + scale) continue;
                Quad(vertices, p.x - 14 * scale, p.y - scale, 28 * scale, 7 * scale, Ink);
                Quad(vertices, p.x - 12 * scale, p.y + scale, 24 * scale * Mathf.Clamp01(unit.Vitality),
                    3 * scale, unit.HasRallyBuff ? (Color32)Gold : team);
            }
        }

        static void Quad(VertexHelper v, float x, float y, float w, float h, Color32 tint)
        {
            int n = v.currentVertCount;
            v.AddVert(new Vector3(x,y), tint, Vector2.zero);
            v.AddVert(new Vector3(x,y+h), tint, Vector2.zero);
            v.AddVert(new Vector3(x+w,y+h), tint, Vector2.zero);
            v.AddVert(new Vector3(x+w,y), tint, Vector2.zero);
            v.AddTriangle(n,n+1,n+2);
            v.AddTriangle(n,n+2,n+3);
        }
    }
}
