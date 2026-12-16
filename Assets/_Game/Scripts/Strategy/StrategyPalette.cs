using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Strategy
{
    internal sealed class StrategyPalette
    {
        const string Root = "Baked/";
        HexBuildSlot[] observed;
        ValleyBoard board;
        Texture2D atlas;
        Material ground;
        Vector3 center;

        public void Prepare(RegionDetailMapController map, Vector3 home, Vector3 gate)
        {
            var root = map.regionCamera.transform.parent;
            observed = map.buildSlots;
            var territory = root.GetComponentInChildren<TerritoryController>(true);
            if (territory != null)
            {
                HideDiorama(territory.enemyVisualRoot);
                HideDiorama(territory.playerVisualRoot);
            }
            foreach (var tile in map.terrainCells)
                if (tile != null) HideDiorama(tile.gameObject);

            board = Object.Instantiate(Resources.Load<GameObject>(Root+"Valley"), home, Quaternion.identity, root).GetComponent<ValleyBoard>();
            center = board.ground.transform.position;
            ground = board.ground.material;
            Object.Instantiate(Resources.Load<GameObject>(Root+"Gate"), gate, Quaternion.identity, root);
            foreach (var slot in observed)
            {
                if (slot == null) continue;
                if (slot.TryGetComponent<MeshFilter>(out var filter)) filter.sharedMesh = board.overlay;
                if (slot.outlineVisual != null) slot.outlineVisual.transform.localPosition += Vector3.up * .67f;
                slot.Cleared += board.SetOccupied;
                board.SetOccupied(slot);
            }
            var border = root.Find("RegionDetailOuterBoundary");
            if (border != null) border.GetComponent<MeshRenderer>().enabled = false;
            board.SetDistance(19);
        }

        static void HideDiorama(GameObject root)
        {
            if (root==null) return;
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.GetComponentInParent<BuildingController>()==null) renderer.enabled=false;
        }

        static string ModelPath(BuildingController building, int level)
        {
            string side = building.ownerTeam == Team.Enemy ? "Enemy" : "Player";
            return $"{Root}Buildings/{side}{building.definition.kind}{level}";
        }

        public static void Preload(BuildingController building)
        {
            if (!building || !building.definition) return;
            for (int i = 0; i < building.levelVisuals.Length; i++)
                Resources.LoadAsync<GameObject>(ModelPath(building, i));
        }

        public void Prepare(BuildingController building)
        {
            if (building.definition == null) return;
            var position = building.transform.position;
            position.y = 1.13f;
            for (int i = 0; i < building.levelVisuals.Length; i++)
            {
                var level = building.levelVisuals[i];
                if (level == null || level.transform.Find("Valley model") != null) continue;
                var prefab = Resources.Load<GameObject>(ModelPath(building, i));
                if (prefab == null) continue;
                foreach (var renderer in level.GetComponentsInChildren<MeshRenderer>(true)) renderer.enabled = false;
                var model = Object.Instantiate(prefab, position, Quaternion.identity);
                model.name = "Valley model";
                model.transform.SetParent(level.transform, true);
            }
        }

        public void SetDistance(float size) => board.SetDistance(size);

        public void SetRegion(string region)
        {
            if (atlas != null && atlas.name == region) return;
            atlas = Resources.Load<Texture2D>(Root+"Terrain/"+region) ?? Resources.Load<Texture2D>(Root+"Terrain/home_keep");
            ground.SetTexture("_BaseMap", atlas);
        }

        public void DrawMini(Rect rect, Vector2 min, Vector2 max)
        {
            var uv=new Rect(.5f+(min.x-center.x)/192,.5f+(min.y-center.z)/144,
                            (max.x-min.x)/192,(max.y-min.y)/144);
            GUI.DrawTextureWithTexCoords(rect,atlas,uv);
        }

        public void Dispose()
        {
            if (observed != null && board != null)
                foreach (var slot in observed)
                    if (slot != null) slot.Cleared -= board.SetOccupied;
            if (ground != null) Object.Destroy(ground);
        }
    }
}
