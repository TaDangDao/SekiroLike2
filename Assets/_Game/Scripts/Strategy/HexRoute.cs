using System.Collections.Generic;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // Breadth-first search over walkable hexes with clear-path checks for smooth RTS movement.
    internal sealed class HexRoute
    {
        static readonly Vector2Int[] Steps =
        {
            Vector2Int.right, Vector2Int.left, Vector2Int.up,
            Vector2Int.down, new Vector2Int(-1, 1), new Vector2Int(1, -1)
        };

        readonly Dictionary<Vector2Int, HexBuildSlot> board = new Dictionary<Vector2Int, HexBuildSlot>();
        readonly Queue<HexBuildSlot> frontier = new Queue<HexBuildSlot>();
        readonly Dictionary<HexBuildSlot, HexBuildSlot> previous = new Dictionary<HexBuildSlot, HexBuildSlot>();

        Vector3 origin;
        float spacing = 6f;
        public HexRoute(HexBuildSlot[] slots)
        {
            if (slots == null) return;
            foreach (var slot in slots)
            {
                if (slot != null)
                {
                    board[slot.gridCoordinate] = slot;
                }
            }
            foreach (var pair in board)
            {
                if (!board.TryGetValue(pair.Key + Vector2Int.right, out var right)) continue;
                float size = right.transform.position.x - pair.Value.transform.position.x;
                if (size <= 0) continue;
                spacing = size;
                origin = pair.Value.transform.position - new Vector3((pair.Key.x + pair.Key.y * 0.5f) * size, 0, pair.Key.y * size * 0.8660254f);
                break;
            }
        }

        // Convert to fractional axial coordinates, then round on the cube grid.
        HexBuildSlot CellAt(Vector3 position)
        {
            Vector3 delta = (position - origin) / spacing;
            float r = delta.z / 0.8660254f;
            float q = delta.x - 0.5f * r;
            float t = -q - r;
            int x = Mathf.RoundToInt(q), y = Mathf.RoundToInt(r), z = Mathf.RoundToInt(t);
            float dx = Mathf.Abs(x - q), dy = Mathf.Abs(y - r), dz = Mathf.Abs(z - t);
            if (dx > dy && dx > dz) x = -y - z;
            else if (dy > dz) y = -x - z;
            board.TryGetValue(new Vector2Int(x, y), out var cell);
            return cell;
        }

        public Vector3 ReachablePoint(Vector3 p)
        {
            if (Walkable(CellAt(p))) return p;
            var cell = Nearest(p);
            return cell != null ? cell.transform.position : p;
        }

        static bool Walkable(HexBuildSlot slot)
        {
            return slot != null && slot.isActiveAndEnabled && !slot.IsOccupied;
        }

        HexBuildSlot Nearest(Vector3 position)
        {
            var exact = CellAt(position);
            if (Walkable(exact)) return exact;
            HexBuildSlot result = null;
            float distance = float.PositiveInfinity;
            foreach (var tile in board.Values)
            {
                if (tile == null || !tile.isActiveAndEnabled) continue;
                if (tile.IsOccupied) continue;
                float d = (position - tile.transform.position).sqrMagnitude;
                if (d >= distance) continue;
                distance = d;
                result = tile;
            }

            return result;
        }

        public bool HasClearPath(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            delta.y = 0f;
            float length = delta.magnitude;
            if (length <= 3f) return true;
            int samples = Mathf.Max(2, Mathf.CeilToInt(length / (spacing * 0.22f)));
            for (int i = 1; i < samples; i++)
            {
                Vector3 sample = Vector3.Lerp(from, to, (float)i / samples);
                HexBuildSlot tile = CellAt(sample);
                if (tile == null || !Walkable(tile))
                {
                    return false;
                }
            }

            return true;
        }

        public void Plan(Vector3 from, Vector3 to, Stack<Vector3> route)
        {
            route.Clear();
            var start = Nearest(from);
            var end = Nearest(to);
            if (start == null || end == null || start == end) return;
            previous.Clear();
            frontier.Clear();
            previous[start] = null;
            frontier.Enqueue(start);
            while (frontier.Count != 0)
            {
                var current = frontier.Dequeue();
                if (current == end) break;
                foreach (var step in Steps)
                {
                    if (!board.TryGetValue(current.gridCoordinate + step, out var next) || !Walkable(next) ||
                        previous.ContainsKey(next)) continue;
                    previous.Add(next, current);
                    frontier.Enqueue(next);
                }
            }

            if (!previous.ContainsKey(end)) return;
            for (var tile = end; tile != start; tile = previous[tile])
            {
                route.Push(tile.transform.position);
                if (HasClearPath(from, tile.transform.position)) break;
            }
        }
    }
}
