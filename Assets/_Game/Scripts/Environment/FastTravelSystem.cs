using System.Collections.Generic;
using SekiroLike.Player;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SekiroLike.Environment
{
    // FastTravelSystem draws the idol travel menu and teleports the player between unlocked points.
    public class FastTravelSystem : MonoBehaviour
    {
        public static FastTravelSystem Instance { get; private set; }

        public PlayerMovement player;
        public List<FastTravelPoint> points = new List<FastTravelPoint>();
        public FastTravelPoint CurrentPoint { get; private set; }
        public bool menuOpen;

        Vector2 scroll;
        GUIStyle headerStyle;
        GUIStyle wrapStyle;

        void Awake()
        {
            // Awake establishes the singleton used by points and fills the point list for rebuilt scenes.
            Instance = this;
            RefreshPoints();
        }

        void Start()
        {
            // Start resolves the player after scene creation has finished.
            ResolvePlayer();
        }

        void Update()
        {
            // Update toggles the travel menu when the player interacts at a discovered point.
            if (player == null)
            {
                ResolvePlayer();
            }

            if (CurrentPoint != null && ReadInteractPressed())
            {
                menuOpen = !menuOpen;
            }

            if (ReadClosePressed())
            {
                menuOpen = false;
            }
        }

        void OnGUI()
        {
            // OnGUI keeps this prototype independent from authored UI prefabs.
            EnsureStyles();

            if (CurrentPoint != null && !menuOpen)
            {
                GUI.Label(new Rect(20f, Screen.height - 82f, 560f, 26f), "F: Fast Travel - " + CurrentPoint.displayName, headerStyle);
            }

            if (!menuOpen)
            {
                return;
            }

            Rect rect = new Rect(Screen.width * 0.5f - 230f, Screen.height * 0.5f - 210f, 460f, 420f);
            GUI.Window(52001, rect, DrawTravelWindow, "Fast Travel");
        }

        public void SetCurrentPoint(FastTravelPoint point)
        {
            // point is the nearby idol; setting it enables prompts and ensures it is registered.
            CurrentPoint = point;
            if (point != null && !points.Contains(point))
            {
                points.Add(point);
            }
        }

        public void ClearCurrentPoint(FastTravelPoint point)
        {
            // point must match the current point so overlapping trigger exits cannot clear a newer point.
            if (CurrentPoint == point)
            {
                CurrentPoint = null;
                menuOpen = false;
            }
        }

        public void RefreshPoints()
        {
            // RefreshPoints gathers every point in the active scene so manually placed points appear in the menu.
            points.Clear();
            points.AddRange(FindObjectsByType<FastTravelPoint>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
        }

        void DrawTravelWindow(int windowId)
        {
            // windowId is supplied by IMGUI; the contents list only unlocked destinations.
            GUILayout.Label("Unlocked Sculptor Idols", headerStyle);
            GUILayout.Label("Travel is available only from a discovered point.", wrapStyle);
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(310f));

            foreach (FastTravelPoint point in points)
            {
                if (point == null || !point.IsUnlocked)
                {
                    continue;
                }

                GUI.enabled = point != CurrentPoint;
                if (GUILayout.Button(point.areaName + " - " + point.displayName, GUILayout.Height(34f)))
                {
                    TravelTo(point);
                }
            }

            GUI.enabled = true;
            GUILayout.EndScrollView();

            if (GUILayout.Button("Close"))
            {
                menuOpen = false;
            }
        }

        void TravelTo(FastTravelPoint point)
        {
            // point supplies the destination transform; CharacterController is disabled during repositioning to avoid collision snapping.
            if (point == null || player == null || point.arrivalPoint == null)
            {
                return;
            }

            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller != null)
            {
                controller.enabled = false;
            }

            player.transform.position = point.arrivalPoint.position + Vector3.up * 0.1f;
            player.transform.rotation = point.arrivalPoint.rotation;

            if (controller != null)
            {
                controller.enabled = true;
            }

            CurrentPoint = point;
            menuOpen = false;
        }

        void ResolvePlayer()
        {
            // ResolvePlayer finds the player movement component in scenes where the builder did not assign it.
            if (player == null)
            {
                player = FindFirstObjectByType<PlayerMovement>();
            }
        }

        void EnsureStyles()
        {
            // EnsureStyles lazily creates reusable text styles for the travel menu.
            if (headerStyle != null)
            {
                return;
            }

            headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            wrapStyle = new GUIStyle(GUI.skin.label)
            {
                wordWrap = true
            };
        }

        bool ReadInteractPressed()
        {
            // ReadInteractPressed supports both Input System and legacy input for the F key.
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.fKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.F);
#endif
        }

        bool ReadClosePressed()
        {
            // ReadClosePressed closes the menu with Escape.
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}
