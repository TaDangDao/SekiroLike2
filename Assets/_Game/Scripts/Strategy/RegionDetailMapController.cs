using System.Collections.Generic;
using SekiroLike.Campaign;
using UnityEngine;

namespace SekiroLike.Strategy
{
    // Shows the selected world-map province as a matching RTS hex island and restricts placement to those cells.
    public class RegionDetailMapController : MonoBehaviour
    {
        public RegionDetailHexCell[] terrainCells;
        public HexBuildSlot[] buildSlots;
        public HexBuildingPlacementController placement;
        public Camera regionCamera;
        public StrategyRtsCameraController rtsCamera;
        public float cameraPadding = 10f;
        public float minimumCameraSize = 18f;
        public bool showAllWhenNoRegion = true;
        public bool showFullDetailTerrainForOwnedRegions = true;
        public Vector2Int[] obstacleCells;
        public Color boundaryColor = new Color(0.12f, 1f, 0.86f, 1f);
        public float boundaryRadius = 3.39f;
        public float boundaryHeightOffset = 1.18f;
        public float boundaryWidth = 0.52f;

        readonly HashSet<Vector2Int> activeCells = new HashSet<Vector2Int>();
        readonly HashSet<Vector2Int> obstacleSet = new HashSet<Vector2Int>();
        readonly HashSet<BuildingController> allBuildings = new HashSet<BuildingController>();
        readonly HashSet<BuildingController> visibleBuildings = new HashSet<BuildingController>();
        readonly Dictionary<Vector2Int, Vector3> terrainPositions = new Dictionary<Vector2Int, Vector3>(256);
        readonly List<HexBuildSlot> activeSlots = new List<HexBuildSlot>(64);
        Mesh boundaryMesh;
        MeshRenderer boundaryRenderer;
        bool fullTerrainReady;
        Material boundaryMaterial;

        static readonly Vector2Int[] AxialDirections =
        {
            new Vector2Int(1, 0),
            new Vector2Int(1, -1),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0),
            new Vector2Int(-1, 1),
            new Vector2Int(0, 1)
        };

        public void ShowRegion(WorldMapRegion region)
        {
            bool useFullTerrain = showFullDetailTerrainForOwnedRegions && region != null && region.IsPlayerOwned;
            if (useFullTerrain && fullTerrainReady) return;
            fullTerrainReady = useFullTerrain;
            activeCells.Clear();
            obstacleSet.Clear();
            terrainPositions.Clear();
            if (obstacleCells != null)
            {
                for (int i = 0; i < obstacleCells.Length; i++)
                {
                    obstacleSet.Add(obstacleCells[i]);
                }
            }

            if (!useFullTerrain && region != null)
            {
                Vector2Int[] cells = region.GetProvinceCells();
                for (int i = 0; i < cells.Length; i++)
                {
                    activeCells.Add(cells[i]);
                }
            }

            Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBounds = false;
            allBuildings.Clear();
            visibleBuildings.Clear();

            if (terrainCells != null)
            {
                for (int i = 0; i < terrainCells.Length; i++)
                {
                    RegionDetailHexCell cell = terrainCells[i];
                    if (cell == null)
                    {
                        continue;
                    }

                    terrainPositions[cell.mapCoordinate] = cell.transform.position;
                    if (useFullTerrain)
                    {
                        activeCells.Add(cell.mapCoordinate);
                    }
                }
            }

            bool showAll = activeCells.Count == 0 && showAllWhenNoRegion;
            if (showAll)
            {
                foreach (Vector2Int coordinate in terrainPositions.Keys)
                {
                    activeCells.Add(coordinate);
                }
            }

            if (terrainCells != null)
            {
                for (int i = 0; i < terrainCells.Length; i++)
                {
                    RegionDetailHexCell cell = terrainCells[i];
                    if (cell == null)
                    {
                        continue;
                    }

                    bool visible = showAll || activeCells.Contains(cell.mapCoordinate);
                    cell.SetVisible(visible);
                    if (visible)
                    {
                        Encapsulate(ref bounds, ref hasBounds, cell.transform.position);
                    }
                }
            }

            activeSlots.Clear();
            if (buildSlots != null)
            {
                for (int i = 0; i < buildSlots.Length; i++)
                {
                    HexBuildSlot slot = buildSlots[i];
                    if (slot == null)
                    {
                        continue;
                    }

                    if (slot.placedBuilding != null)
                    {
                        allBuildings.Add(slot.placedBuilding);
                    }

                    bool visible = (showAll || activeCells.Contains(slot.mapCoordinate)) && !obstacleSet.Contains(slot.mapCoordinate);
                    slot.gameObject.SetActive(visible);
                    if (visible)
                    {
                        activeSlots.Add(slot);
                        if (slot.placedBuilding != null)
                        {
                            visibleBuildings.Add(slot.placedBuilding);
                        }

                        Encapsulate(ref bounds, ref hasBounds, slot.transform.position);
                    }
                }
            }

            foreach (BuildingController building in allBuildings)
            {
                if (building != null)
                {
                    building.gameObject.SetActive(visibleBuildings.Contains(building));
                }
            }

            if (placement != null)
            {
                placement.slots = activeSlots.ToArray();
            }

            ApplyCameraBounds(bounds, hasBounds);
            // The baked island already includes the coastline for the full board.
            if (!useFullTerrain) RebuildBoundary();
            if (boundaryRenderer) boundaryRenderer.enabled = !useFullTerrain;
        }

        void ApplyCameraBounds(Bounds bounds, bool hasBounds)
        {
            if (!hasBounds)
            {
                return;
            }

            Vector3 center = bounds.center;
            if (rtsCamera != null)
            {
                rtsCamera.minBounds = new Vector2(bounds.min.x - cameraPadding, bounds.min.z - cameraPadding);
                rtsCamera.maxBounds = new Vector2(bounds.max.x + cameraPadding, bounds.max.z + cameraPadding);
            }

            if (regionCamera != null)
            {
                regionCamera.transform.position = new Vector3(center.x, regionCamera.transform.position.y, center.z);
                float widthSize = bounds.size.x * 0.56f;
                float heightSize = bounds.size.z * 0.62f;
                regionCamera.orthographicSize = Mathf.Max(minimumCameraSize, widthSize, heightSize);
            }
        }

        static void Encapsulate(ref Bounds bounds, ref bool hasBounds, Vector3 position)
        {
            if (!hasBounds)
            {
                bounds = new Bounds(position, Vector3.zero);
                hasBounds = true;
                return;
            }

                bounds.Encapsulate(position);
        }

        void RebuildBoundary()
        {
            if (boundaryMesh == null)
            {
                var root = new GameObject("RegionDetailOuterBoundary");
                root.transform.SetParent(regionCamera != null ? regionCamera.transform.parent : transform, false);
                root.layer = root.transform.parent != null ? root.transform.parent.gameObject.layer : gameObject.layer;
                boundaryMesh = new Mesh { name = "Region perimeter" };
                root.AddComponent<MeshFilter>().sharedMesh = boundaryMesh;
                boundaryRenderer = root.AddComponent<MeshRenderer>();
                boundaryRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                boundaryRenderer.receiveShadows = false;
                boundaryRenderer.sharedMaterial = EnsureBoundaryMaterial();
            }
            boundaryMesh.Clear();
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var toLocal = boundaryRenderer.transform.worldToLocalMatrix;
            Vector3[] corners = CreateHexCorners(Mathf.Max(0.01f, boundaryRadius));
            int[] edgeStartByDirection = { 1, 0, 5, 4, 3, 2 };
            int[] edgeEndByDirection = { 2, 1, 0, 5, 4, 3 };

            foreach (Vector2Int cell in activeCells)
            {
                if (!terrainPositions.TryGetValue(cell, out Vector3 center))
                {
                    continue;
                }

                Vector2Int axial = OffsetToAxial(cell);
                Vector3 lineCenter = center + Vector3.up * boundaryHeightOffset;
                for (int direction = 0; direction < AxialDirections.Length; direction++)
                {
                    Vector2Int neighbor = AxialToOffset(axial + AxialDirections[direction]);
                    if (activeCells.Contains(neighbor))
                    {
                        continue;
                    }

                    Vector3 a = lineCenter + corners[edgeStartByDirection[direction]];
                    Vector3 b = lineCenter + corners[edgeEndByDirection[direction]];
                    Vector3 side = Vector3.Cross((b - a).normalized, Vector3.up) * (boundaryWidth * 0.5f);
                    int n = vertices.Count;
                    vertices.Add(toLocal.MultiplyPoint3x4(a - side));
                    vertices.Add(toLocal.MultiplyPoint3x4(a + side));
                    vertices.Add(toLocal.MultiplyPoint3x4(b - side));
                    vertices.Add(toLocal.MultiplyPoint3x4(b + side));
                    triangles.Add(n);
                    triangles.Add(n + 1);
                    triangles.Add(n + 2);
                    triangles.Add(n + 2);
                    triangles.Add(n + 1);
                    triangles.Add(n + 3);
                }
            }
            boundaryMesh.SetVertices(vertices);
            boundaryMesh.SetTriangles(triangles, 0);
        }

        void OnDestroy()
        {
            if (boundaryMesh != null) Destroy(boundaryMesh);
            if (boundaryMaterial != null) Destroy(boundaryMaterial);
        }

        Material EnsureBoundaryMaterial()
        {
            if (boundaryMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                    ?? Shader.Find("Sprites/Default")
                    ?? Shader.Find("Unlit/Color")
                    ?? Shader.Find("Standard");
                boundaryMaterial = new Material(shader) { name = "MAT_RuntimeRegionDetailOuterBoundary" };
                boundaryMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Overlay;
            }

            boundaryMaterial.color = boundaryColor;
            if (boundaryMaterial.HasProperty("_BaseColor"))
            {
                boundaryMaterial.SetColor("_BaseColor", boundaryColor);
            }

            if (boundaryMaterial.HasProperty("_EmissionColor"))
            {
                boundaryMaterial.SetColor("_EmissionColor", boundaryColor * 1.5f);
                boundaryMaterial.EnableKeyword("_EMISSION");
            }

            return boundaryMaterial;
        }

        static Vector3[] CreateHexCorners(float radius)
        {
            Vector3[] corners = new Vector3[6];
            for (int i = 0; i < corners.Length; i++)
            {
                float angle = Mathf.Deg2Rad * (90f - i * 60f);
                corners[i] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            }

            return corners;
        }

        static Vector2Int OffsetToAxial(Vector2Int offsetCoordinate)
        {
            int q = offsetCoordinate.x - (offsetCoordinate.y - (offsetCoordinate.y & 1)) / 2;
            return new Vector2Int(q, offsetCoordinate.y);
        }

        static Vector2Int AxialToOffset(Vector2Int axialCoordinate)
        {
            int column = axialCoordinate.x + (axialCoordinate.y - (axialCoordinate.y & 1)) / 2;
            return new Vector2Int(column, axialCoordinate.y);
        }
    }
}
