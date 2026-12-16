using System.Collections.Generic;
using UnityEngine;

namespace SekiroLike.UI
{
    // PierceAttackWarningUI draws a short-lived world-space warning above an enemy before a thrust attack lands.
    public class PierceAttackWarningUI : MonoBehaviour
    {
        static readonly List<PierceAttackWarningUI> active = new List<PierceAttackWarningUI>();
        internal static IReadOnlyList<PierceAttackWarningUI> Active => active;

        void OnEnable() => active.Add(this);
        void OnDisable()
        {
            active.Remove(this);
            visibleUntil = 0;
        }

        public Transform warningPoint;
        public Vector3 worldOffset = new Vector3(0f, 2.35f, 0f);
        public string warningText = "PIERCE";
        public string hintText = "W + SPACE";
        public Color warningColor = new Color(1f, 0.18f, 0.08f, 1f);
        public Color hintColor = new Color(1f, 0.92f, 0.35f, 1f);

        float visibleUntil;
        bool showLabel;
        GUIStyle warningStyle;
        GUIStyle hintStyle;

        public void Hide() => visibleUntil = 0;
        public bool IsActive => Time.time < visibleUntil;

        public void Show(float duration, bool drawLabel = true)
        {
            // duration controls how long the warning stays visible during the attack windup and active frames.
            visibleUntil = Time.time + Mathf.Max(0.05f, duration);
            showLabel = drawLabel;
        }

        void OnGUI()
        {
            // OnGUI projects the enemy's world position to screen space so the warning follows the target's head.
            if (!showLabel || !IsActive)
            {
                return;
            }

            Camera camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            Vector3 worldPosition = warningPoint != null ? warningPoint.position : transform.position + worldOffset;
            Vector3 screenPosition = camera.WorldToScreenPoint(worldPosition);
            if (screenPosition.z <= 0f)
            {
                return;
            }

            EnsureStyles();
            float pulse = 0.82f + Mathf.Sin(Time.time * 18f) * 0.18f;
            Color oldColor = GUI.color;
            GUI.color = Color.white * pulse;

            float x = screenPosition.x - 72f;
            float y = Screen.height - screenPosition.y - 38f;
            GUI.Label(new Rect(x, y, 144f, 24f), warningText, warningStyle);
            GUI.Label(new Rect(x, y + 22f, 144f, 20f), hintText, hintStyle);
            GUI.color = oldColor;
        }

        void EnsureStyles()
        {
            // EnsureStyles lazily creates GUI styles once because IMGUI may be called multiple times per frame.
            if (warningStyle != null && hintStyle != null)
            {
                return;
            }

            warningStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 22,
                fontStyle = FontStyle.Bold
            };
            warningStyle.normal.textColor = warningColor;

            hintStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };
            hintStyle.normal.textColor = hintColor;
        }
    }
}
