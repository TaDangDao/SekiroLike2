using UnityEngine;

namespace SekiroLike.Strategy
{
    // Shared geometry is immutable. Only one 16-bit visibility mask changes on placement.
    public sealed class ValleyBoard : MonoBehaviour
    {
        public const int Block = 4;
        public const int Columns = 19, Rows = 17;
        public const int Across = (Columns + Block - 1) / Block;
        public const int Count = Across * ((Rows + Block - 1) / Block);
        public MeshRenderer ground;
        public Mesh overlay;
        public MeshFilter[] chunks = new MeshFilter[Count];
        public Mesh[] near = new Mesh[Count], far = new Mesh[Count];
        readonly int[] masks = new int[Count];
        MaterialPropertyBlock properties;
        static readonly int Occupied = Shader.PropertyToID("_Occupied");
        bool distant;

        public static int Index(Vector2Int c) => c.x / Block + c.y / Block * Across;
        public static int Bit(Vector2Int c) => c.x % Block + c.y % Block * Block;

        public void SetOccupied(HexBuildSlot slot)
        {
            var coord = slot.mapCoordinate;
            int i = Index(coord);
            int bit = 1 << Bit(coord);
            int updated = slot.IsOccupied ? masks[i] | bit : masks[i] & ~bit;
            if (updated == masks[i] || chunks[i] == null) return;
            masks[i] = updated;
            properties ??= new MaterialPropertyBlock();
            properties.SetFloat(Occupied, updated);
            chunks[i].GetComponent<MeshRenderer>().SetPropertyBlock(properties);
        }

        public void SetDistance(float size)
        {
            float threshold = GameGraphics.FoliageThreshold;
            bool next = size > threshold + (distant ? -1 : 1);
            if (next == distant) return;
            distant = next;
            for(int i=0; i<chunks.Length; i++)
                if(chunks[i] != null) chunks[i].sharedMesh = distant ? far[i] : near[i];
        }
    }
}
