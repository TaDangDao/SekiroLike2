using System.Collections.Generic;
using UnityEngine;

namespace SekiroLike.UI
{
    internal static class GameHud
    {
        public static readonly Color Ink = new Color32(13, 27, 34, 246);
        public static readonly Color Slate = new Color32(34, 56, 65, 255);
        public static readonly Color Gold = new Color32(255, 209, 112, 255);
        public static readonly Color Paper = new Color32(250, 246, 226, 255);
        public static readonly Color Muted = new Color32(176, 201, 203, 255);
        public static readonly Color Jade = new Color32(93, 231, 186, 255);
        public static readonly Color Red = new Color32(255, 108, 83, 255);
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();

        public static float Scale => Mathf.Min(Screen.width / 1440f, Screen.height / 810f);
        public static float Width => Screen.width / Scale;
        public static float Height => Screen.height / Scale;

        public static void Fill(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, 0);
        }

        public static void Bar(Rect rect, float value, Color color)
        {
            Fill(rect, Ink);
            rect.x += 2;
            rect.y += 2;
            rect.width = (rect.width - 4) * Mathf.Clamp01(value);
            rect.height -= 4;
            if (rect.width > 0) Fill(rect, color);
        }

        public static void Text(Rect rect, string text, int size, Color color, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            if (Event.current.type != EventType.Repaint) return;
            int key = size * 32 + (int)align * 2 + (bold ? 1 : 0);
            if (!styles.TryGetValue(key, out var style))
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = align,
                    fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, wordWrap = false, padding = new RectOffset() };
                styles.Add(key, style);
            }
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
        }

        public static bool Button(Rect rect, string title, bool active = false, string hint = null)
        {
            Color color = active ? Gold : Slate;
            Fill(rect, rect.Contains(Event.current.mousePosition) ? Color.Lerp(color, Color.white, 0.14f) : color);
            var line = rect;
            if (hint != null) line.height = rect.height * 0.57f;
            Text(line, title, 18, active ? Ink : Paper, true, TextAnchor.MiddleCenter);
            if (hint != null)
            {
                line.y += line.height - 5;
                line.height = rect.height * 0.42f;
                Text(line, hint, 15, active ? Ink : Muted, false, TextAnchor.MiddleCenter);
            }
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }
    }
}
