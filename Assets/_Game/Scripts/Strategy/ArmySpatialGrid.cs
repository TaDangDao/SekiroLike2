using System.Collections.Generic;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // One spatial index per simulation frame. Buckets contain indices, never pooled object references.
    internal sealed class ArmySpatialGrid
    {
        const float CellSize = 6f;
        readonly Dictionary<Vector2Int, int> heads = new();
        readonly List<int> next = new();
        readonly List<ArmyUnitAI> units = new();
        int builtFrame = -1;

        public void Register(ArmyUnitAI unit)
        {
            units.Add(unit);
            builtFrame = -1;
        }

        public void Remove(ArmyUnitAI unit)
        {
            units.Remove(unit);
            builtFrame = -1;
        }

        static Vector2Int Cell(Vector3 p) =>
            new(Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.z / CellSize));

        void Rebuild()
        {
            heads.Clear();
            next.Clear();
            for (int i = 0; i < units.Count; i++)
            {
                var cell = Cell(units[i].transform.position);
                next.Add(heads.TryGetValue(cell, out int head) ? head : -1);
                heads[cell] = i;
            }
            builtFrame = Time.frameCount;
        }

        public void Query(Vector3 center, float radius, List<ArmyUnitAI> results)
        {
            if (builtFrame != Time.frameCount) Rebuild();
            results.Clear();
            var min = Cell(center - Vector3.one * radius);
            var max = Cell(center + Vector3.one * radius);
            for (int z = min.y; z <= max.y; z++)
            for (int x = min.x; x <= max.x; x++)
            {
                if (!heads.TryGetValue(new Vector2Int(x, z), out int index)) continue;
                for (; index >= 0; index = next[index]) results.Add(units[index]);
            }
        }
    }
}
