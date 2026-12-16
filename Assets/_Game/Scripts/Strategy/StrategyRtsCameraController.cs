using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace SekiroLike.Strategy
{
    // StrategyRtsCameraController gives region detail mode RTS camera panning, edge-scrolling, zoom, and focus.
    public class StrategyRtsCameraController : MonoBehaviour
    {
        public Camera targetCamera;
        public bool inputEnabled;
        public Vector2 minBounds = new Vector2(130f, -95f);
        public Vector2 maxBounds = new Vector2(200f, 35f);
        public float dragPanSpeed = 0.03f;
        public float keyboardPanSpeed = 28f;
        public bool edgeScrollEnabled = true;
        public float edgeScrollMargin = 12f;
        public float edgeScrollSpeed = 24f;
        public float cameraSmoothSpeed = 18f;
        public float minZoom = 12f;
        public float maxZoom = 46f;
        public float zoomSpeed = 0.1f;

        internal bool SuppressEdgeScroll { get; set; }

        Vector2 previousPointerPosition;
        Vector3 targetPosition;
        float targetZoom;
        bool pointerDown;

        void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = GetComponent<Camera>();
            }

            SyncTargets();
        }

        void OnEnable()
        {
            SyncTargets();
        }

        void Update()
        {
            if (!inputEnabled || targetCamera == null || !targetCamera.enabled)
            {
                return;
            }

            HandleKeyboardPan();
            HandleEdgePan();
            HandlePointerPan();
            HandleZoom();
            ApplySmoothing();
        }

        const float Pitch = 51f;
        float Back => (targetCamera.transform.position.y - 0.6f) / Mathf.Tan(Pitch * Mathf.Deg2Rad);
        public void Focus(Vector3 point, float zoom = 0)
        {
            if (targetCamera == null) return;
            float back = Back;
            targetCamera.transform.rotation = Quaternion.Euler(Pitch, 0, 0);
            targetPosition = new Vector3(point.x, targetCamera.transform.position.y, point.z - back);
            if (zoom > 0) targetZoom = Mathf.Clamp(zoom, minZoom, maxZoom);
        }

        void HandleKeyboardPan()
        {
            Vector2 move = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                move.x = ReadKey(keyboard.rightArrowKey) - ReadKey(keyboard.leftArrowKey);
                move.y = ReadKey(keyboard.upArrowKey) - ReadKey(keyboard.downArrowKey);
            }
#else
            move.x = Input.GetAxisRaw("Horizontal");
            move.y = Input.GetAxisRaw("Vertical");
#endif
            if (move.sqrMagnitude > 0.001f)
            {
                Pan(move.normalized * keyboardPanSpeed * Time.unscaledDeltaTime);
            }
        }

        void HandleEdgePan()
        {
            if (!edgeScrollEnabled || SuppressEdgeScroll || pointerDown || !Application.isFocused)
            {
                return;
            }

            Vector2 pointer = GetPointerPosition();
            if (pointer.x < 0f || pointer.y < 0f || pointer.x > Screen.width || pointer.y > Screen.height)
            {
                return;
            }

            Vector2 move = Vector2.zero;
            if (pointer.x <= edgeScrollMargin) move.x -= 1f;
            else if (pointer.x >= Screen.width - edgeScrollMargin) move.x += 1f;
            if (pointer.y <= edgeScrollMargin) move.y -= 1f;
            else if (pointer.y >= Screen.height - edgeScrollMargin) move.y += 1f;

            if (move.sqrMagnitude > 0.001f)
            {
                Pan(move.normalized * edgeScrollSpeed * Time.unscaledDeltaTime);
            }
        }

        void HandlePointerPan()
        {
            Vector2 current = GetPointerPosition();
            if (GetMiddleDown())
            {
                pointerDown = true;
                previousPointerPosition = current;
            }

            if (pointerDown && GetMiddleHeld())
            {
                Vector2 delta = current - previousPointerPosition;
                Pan(new Vector2(-delta.x, -delta.y) * (2f * targetCamera.orthographicSize / Mathf.Max(1, targetCamera.pixelHeight)));
                previousPointerPosition = current;
            }

            if (GetMiddleUp())
            {
                pointerDown = false;
            }
        }

        void HandleZoom()
        {
            float scroll = 0f;
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                scroll = mouse.scroll.ReadValue().y;
            }
#else
            scroll = Input.mouseScrollDelta.y;
#endif
            if (Mathf.Abs(scroll) > 0.01f)
            {
                targetZoom = Mathf.Clamp(targetZoom - Mathf.Sign(scroll) * targetZoom * zoomSpeed, minZoom, maxZoom);
            }
        }

        void Pan(Vector2 worldDelta)
        {
            targetPosition.x = Mathf.Clamp(targetPosition.x + worldDelta.x, minBounds.x, maxBounds.x);
            targetPosition.z = Mathf.Clamp(targetPosition.z + worldDelta.y, minBounds.y - Back, maxBounds.y - Back);
        }

        void ApplySmoothing()
        {
            float paddingX = Mathf.Min((maxBounds.x - minBounds.x) * 0.45f, targetZoom * targetCamera.aspect * 0.7f);
            float paddingZ = Mathf.Min((maxBounds.y - minBounds.y) * 0.45f, targetZoom * 0.6f);
            targetPosition.x = Mathf.Clamp(targetPosition.x, minBounds.x + paddingX, maxBounds.x - paddingX);
            targetPosition.z = Mathf.Clamp(targetPosition.z, minBounds.y + paddingZ - Back, maxBounds.y - paddingZ - Back);
            float blend = 1f - Mathf.Exp(-cameraSmoothSpeed * Time.unscaledDeltaTime);
            targetCamera.transform.position = Vector3.Lerp(targetCamera.transform.position, targetPosition, blend);
            targetCamera.orthographicSize = Mathf.Lerp(targetCamera.orthographicSize, targetZoom, blend);
        }

        void SyncTargets()
        {
            if (targetCamera == null)
            {
                return;
            }

            targetPosition = targetCamera.transform.position;
            targetPosition.x = Mathf.Clamp(targetPosition.x, minBounds.x, maxBounds.x);
            targetPosition.z = Mathf.Clamp(targetPosition.z, minBounds.y - Back, maxBounds.y - Back);
            targetZoom = Mathf.Clamp(targetCamera.orthographicSize, minZoom, maxZoom);
        }

        static Vector2 GetPointerPosition()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            return mouse != null ? mouse.position.ReadValue() : Vector2.zero;
#else
            return Input.mousePosition;
#endif
        }

        static bool GetMiddleDown()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            return mouse != null && mouse.middleButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(2);
#endif
        }

        static bool GetMiddleHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            return mouse != null && mouse.middleButton.isPressed;
#else
            return Input.GetMouseButton(2);
#endif
        }

        static bool GetMiddleUp()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            return mouse != null && mouse.middleButton.wasReleasedThisFrame;
#else
            return Input.GetMouseButtonUp(2);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        static float ReadKey(KeyControl key)
        {
            return key != null && key.isPressed ? 1f : 0f;
        }
#endif
    }
}
