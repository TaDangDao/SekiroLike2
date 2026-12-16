using System.Collections.Generic;
using UnityEngine;

namespace SekiroLike.Campaign
{
    // Coordinates are pixels from the upper left of CampaignAtlas.png.
    // The artwork uses flat-topped hexes, the RTS scene uses pointy-topped rows.
    internal sealed class CampaignAtlasGrid
    {
        const float Radius = 28f;
        const float ColumnStep = Radius * 1.5f;
        const float RowStep = 48.5f;
        static readonly Vector2 Origin = new Vector2(10f, 8f);
        readonly Dictionary<Vector2Int, WorldMapRegion> tiles = new Dictionary<Vector2Int, WorldMapRegion>();
        readonly List<Edge> edges = new List<Edge>();

        struct Edge
        {
            public WorldMapRegion region;
            public Vector2 start;
            public Vector2 direction;
            public float angle;
        }

        public CampaignAtlasGrid(WorldMapRegion[] regions, Vector2 size)
        {
            // Project each visible hex onto the nearest playable cell. Gaps from
            // detail-only obstacles must not create dead spots on the world map.
            var cells = new List<(Vector2 center, WorldMapRegion region)>();
            foreach (WorldMapRegion region in regions)
            {
                if (region == null) continue;
                foreach (Vector2Int cell in region.GetProvinceCells())
                {
                    Vector2 center = ProjectCell(cell, size);
                    cells.Add((center, region));
                }
            }

            for (int x = -1; x <= Mathf.CeilToInt(size.x / ColumnStep); x++)
            {
                for (int y = -1; y <= Mathf.CeilToInt(size.y / RowStep); y++)
                {
                    Vector2Int tile = new Vector2Int(x, y);
                    Vector2 center = Center(tile);
                    float best = float.PositiveInfinity;
                    foreach (var cell in cells)
                    {
                        float distance = (center - cell.center).sqrMagnitude;
                        if (distance >= best) continue;
                        best = distance;
                        tiles[tile] = cell.region;
                    }
                }
            }

            foreach (var tile in tiles)
            {
                Vector2 center = Center(tile.Key);
                for (int side = 0; side < 6; side++)
                {
                    float angle = side * 60f;
                    Vector2 neighbor = center + Direction(angle + 30f) * RowStep;
                    if (RegionAt(neighbor) == tile.Value) continue;
                    edges.Add(new Edge
                    {
                        region = tile.Value,
                        start = center + Direction(angle) * Radius,
                        direction = Direction(angle + 120f),
                        angle = angle + 120f
                    });
                }
            }
        }

        // Leave a small inset for the cropped rightmost column on staggered rows.
        static Vector2 ProjectCell(Vector2Int cell, Vector2 size)
        {
            return new Vector2((cell.x + 0.4f + 0.5f * (cell.y & 1)) * size.x / 19f,
                               (cell.y + 0.5f) * size.y / 17f);
        }

        static Vector2 Direction(float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        static Vector2 Center(Vector2Int tile)
        {
            return Origin + new Vector2(tile.x * ColumnStep, (tile.y + (tile.x & 1) * 0.5f) * RowStep);
        }

        public WorldMapRegion RegionAt(Vector2 point)
        {
            int column = Mathf.FloorToInt((point.x - Origin.x) / ColumnStep);
            float row = (point.y - Origin.y) / RowStep;
            Vector2Int left = new Vector2Int(column, Mathf.RoundToInt(row - (column & 1) * 0.5f));
            Vector2Int right = new Vector2Int(column + 1, Mathf.RoundToInt(row - ((column + 1) & 1) * 0.5f));
            var tile = (Center(left) - point).sqrMagnitude < (Center(right) - point).sqrMagnitude ? left : right;
            return tiles.TryGetValue(tile, out WorldMapRegion region) ? region : null;
        }

        static bool ClipAxis(float p, float direction, float min, float max, ref float from, ref float to)
        {
            if (Mathf.Abs(direction) < 0.0001f) return p >= min && p <= max;
            float a = (min - p) / direction;
            float b = (max - p) / direction;
            from = Mathf.Max(from, Mathf.Min(a, b));
            to = Mathf.Min(to, Mathf.Max(a, b));
            return from < to;
        }

        public void Outline(WorldMapRegion region, Rect viewport, Vector2 offset, float scale, Color color, float thickness)
        {
            if (region == null || Event.current.type != EventType.Repaint) return;
            Matrix4x4 matrix = GUI.matrix;
            Color previous = GUI.color;
            GUI.color = color;
            foreach (Edge edge in edges)
            {
                if (edge.region != region) continue;
                // IMGUI rotates its clip rectangle with the matrix. Clip the line first.
                Vector2 p = viewport.position + offset + edge.start * scale;
                float from = -thickness * 0.3f;
                float to = Radius * scale - from;
                if (!ClipAxis(p.x, edge.direction.x, viewport.xMin, viewport.xMax, ref from, ref to) ||
                    !ClipAxis(p.y, edge.direction.y, viewport.yMin, viewport.yMax, ref from, ref to)) continue;
                GUI.matrix = matrix * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, edge.angle), Vector3.one);
                GUI.DrawTexture(new Rect(from, -thickness * 0.5f, to - from, thickness), Texture2D.whiteTexture);
                GUI.matrix = matrix;
            }
            GUI.color = previous;
        }
    }
}
