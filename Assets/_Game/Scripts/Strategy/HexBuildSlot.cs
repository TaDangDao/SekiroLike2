using UnityEngine;

namespace SekiroLike.Strategy
{
    // HexBuildSlot is a prebuilt clickable cell where the player can place one strategy building.
    public class HexBuildSlot : MonoBehaviour
    {
        public Vector2Int gridCoordinate;
        public Vector2Int mapCoordinate;
        public Transform buildAnchor;
        public BuildingController placedBuilding;
        public Renderer[] renderers;
        public GameObject outlineVisual;
        public bool showOutlineWhenIdle = true;
        public bool showIdleOverlay;
        public bool showOccupiedOverlay;
        public Color emptyColor = new Color(0.2f, 0.9f, 0.45f, 0.08f);
        public Color hoverColor = new Color(1f, 0.86f, 0.22f, 0.48f);
        public Color occupiedColor = new Color(0.28f, 0.48f, 1f, 0.12f);
        public Color blockedColor = new Color(0.9f, 0.18f, 0.12f, 0.45f);
        public Color outlineIdleColor = new Color(0.12f, 1f, 0.85f, 1f);
        public Color outlinePulseColor = new Color(1f, 0.95f, 0.22f, 1f);
        public Color outlineOccupiedColor = new Color(0.35f, 0.7f, 1f, 1f);
        LineRenderer[] outlineLines;
        MaterialPropertyBlock tint;

        public bool IsOccupied => placedBuilding != null;
        public Vector3 BuildPosition => buildAnchor != null ? buildAnchor.position : transform.position;
        public Quaternion BuildRotation => buildAnchor != null ? buildAnchor.rotation : transform.rotation;

        void OnEnable() => Refresh(false, false);

        public event System.Action<HexBuildSlot> Cleared;

        public void Place(BuildingController building)
        {
            placedBuilding = building;
            Cleared?.Invoke(this);
            Refresh(false, false);
        }

        public void Clear()
        {
            placedBuilding = null;
            Cleared?.Invoke(this);
            Refresh(false, false);
        }

        public void Refresh(bool hovered, bool blocked)
        {
            Color color = blocked ? blockedColor : hovered ? hoverColor : IsOccupied ? occupiedColor : emptyColor;
            bool shouldRender = blocked || hovered || showIdleOverlay || IsOccupied && showOccupiedOverlay;
            bool outline = showOutlineWhenIdle || hovered || blocked;
            SetOutlineVisible(outline);
            if (outline && outlineVisual != null)
            {
                outlineLines ??= outlineVisual.GetComponentsInChildren<LineRenderer>(true);
                Color edge = blocked ? blockedColor : hovered ? outlinePulseColor : IsOccupied ? outlineOccupiedColor : outlineIdleColor;
                edge.a = 1;
                foreach (var line in outlineLines) line.startColor = line.endColor = edge;
            }
            if (renderers == null)
            {
                return;
            }

            foreach (Renderer targetRenderer in renderers)
            {
                if (targetRenderer != null)
                {
                    targetRenderer.enabled = shouldRender;
                    if (!shouldRender) continue;
                    tint ??= new MaterialPropertyBlock();
                    tint.SetColor("_BaseColor", color);
                    tint.SetColor("_Color", color);
                    targetRenderer.SetPropertyBlock(tint);
                }
            }
        }

        public void SetOutlineVisible(bool visible)
        {
            if (outlineVisual != null)
            {
                outlineVisual.SetActive(visible);
            }
        }
    }
}
