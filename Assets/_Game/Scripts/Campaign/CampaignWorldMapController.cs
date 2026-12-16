using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SekiroLike.Campaign
{
    public class CampaignWorldMapController : MonoBehaviour
    {
        public Camera mapCamera;
        public WorldMapRegion[] regions;
        public bool interactionEnabled;
        public float dragStartThreshold = 4f;
        public float zoomSpeed = 0.08f;

        public event Action<WorldMapRegion> OnRegionClicked;
        public Texture2D Atlas { get; private set; }
        public float Zoom { get; private set; } = 1f;
        public WorldMapRegion Hovered { get; private set; }

        CampaignAtlasGrid grid;
        Vector2 offset;
        Vector2 pressPosition;
        Vector2 pressOffset;
        bool dragging;
        int pointerControl;
        Vector2 Size => new Vector2(Atlas.width, Atlas.height);

        void Awake()
        {
            Atlas = Resources.Load<Texture2D>("CampaignAtlas");
            grid = new CampaignAtlasGrid(regions, Size);
        }

        void OnDisable()
        {
            ReleasePointer();
            Hovered = null;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) ReleasePointer();
        }

        void Update()
        {
            if (!interactionEnabled || Zoom <= 1f) return;
            Vector2 move = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            Keyboard keys = Keyboard.current;
            if (keys == null) return;
            if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) move.x++;
            if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) move.x--;
            if (keys.wKey.isPressed || keys.upArrowKey.isPressed) move.y++;
            if (keys.sKey.isPressed || keys.downArrowKey.isPressed) move.y--;
#else
            move = new Vector2(-Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
            if (move != Vector2.zero) Pan(offset + move.normalized * (600f * Time.unscaledDeltaTime));
        }

        public void SelectRegion(WorldMapRegion region)
        {
            if (region != null) OnRegionClicked?.Invoke(region);
        }

        public void SetZoom(float zoom)
        {
            ZoomAt(zoom, Size * 0.5f);
        }

        void ZoomAt(float zoom, Vector2 pivot)
        {
            Vector2 focus = (pivot - offset) / Zoom;
            Zoom = Mathf.Clamp(zoom, 1f, 4f);
            Pan(pivot - focus * Zoom);
        }

        void Pan(Vector2 position)
        {
            offset = Vector2.Max(Size * (1f - Zoom), Vector2.Min(position, Vector2.zero));
        }

        internal Vector2 Project(Vector2 source) => offset + source * Zoom;

        void ReleasePointer()
        {
            if (pointerControl != 0 && GUIUtility.hotControl == pointerControl)
                GUIUtility.hotControl = 0;
            pointerControl = 0;
            dragging = false;
        }

        void HandlePointer(Rect bounds, bool blocked)
        {
            Event e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            Vector2 point = e.mousePosition;
            bool inside = !blocked && interactionEnabled && bounds.Contains(point);
            Hovered = inside ? grid.RegionAt((point - offset) / Zoom) : null;

            if (e.type == EventType.ScrollWheel && inside && pointerControl == 0)
            {
                ZoomAt(Zoom * Mathf.Exp(-e.delta.y * zoomSpeed), point);
                e.Use();
            }
            else if (e.type == EventType.MouseDown && inside && e.button == 0 && GUIUtility.hotControl == 0)
            {
                GUIUtility.hotControl = pointerControl = id;
                pressPosition = point;
                pressOffset = offset;
                dragging = false;
                e.Use();
            }
            else if (pointerControl == id && GUIUtility.hotControl == id && e.button == 0 &&
                     (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                Vector2 delta = point - pressPosition;
                dragging |= delta.sqrMagnitude > dragStartThreshold * dragStartThreshold;
                if (dragging) Pan(pressOffset + delta);
                if (e.type == EventType.MouseUp)
                {
                    if (!dragging && inside) SelectRegion(Hovered);
                    ReleasePointer();
                }
                e.Use();
            }
        }

        // The caller draws its controls outside this clipped, atlas-sized viewport.
        public void DrawMap(Rect viewport, WorldMapRegion selected, bool blocked)
        {
            GUI.BeginGroup(viewport);
            HandlePointer(new Rect(Vector2.zero, Size), blocked);
            GUI.DrawTexture(new Rect(offset, Size * Zoom), Atlas);
            GUI.EndGroup();
            Color shadow = new Color(0.08f, 0.11f, 0.12f, 0.9f);
            if (!dragging && Hovered != selected)
            {
                grid.Outline(Hovered, viewport, offset, Zoom, shadow, 3f);
                grid.Outline(Hovered, viewport, offset, Zoom, Color.white, 1.5f);
            }
            grid.Outline(selected, viewport, offset, Zoom, shadow, 6f);
            grid.Outline(selected, viewport, offset, Zoom, new Color32(255, 220, 104, 255), 3f);
        }
    }
}
