using UnityEngine;
using UnityEngine.InputSystem;

namespace SekiroLike.Campaign
{
    // Draw the letterbox and titles only while the camera is under cinematic control.
    internal sealed class DuelTitles
    {
        static readonly Color Gold = new Color32(255, 212, 124, 255);
        static readonly Color Ivory = new Color32(255, 247, 224, 255);
        GUIStyle style;
        // A single bilinear alpha ramp avoids seams between overlapping rectangles.
        Texture2D veil;
        public void Dispose()
        {
            if (veil) Object.Destroy(veil);
        }
        readonly GUIContent label = new();
        string name, rank, quote, title, line;
        Color accent;

        public void Introduce(string commander, DuelPresentation.Introduction intro)
        {
            veil = new Texture2D(128,1,TextureFormat.RGBA32,false) {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            for (int i=0; i<128; i++)
                veil.SetPixel(i,0,new Color(.025f,.032f,.047f,.78f*(1-Mathf.SmoothStep(0,1,(i-19)/108f))));
            veil.Apply(false,true);
            name = commander.ToUpperInvariant();
            rank = intro?.rank;
            quote = intro?.line;
        }

        public void Result(string heading, string detail, Color color)
        {
            title = heading.ToUpperInvariant();
            line = detail;
            accent = color;
        }

        static void Fill(float x, float y, float w, float h, Color color)
        {
            GUI.DrawTexture(new Rect(x,y,w,h), Texture2D.whiteTexture, ScaleMode.StretchToFill,
                true, 0, color, 0, 0);
        }

        void Text(Rect rect, string text, int size, Color color, bool bold = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            style ??= new GUIStyle(GUI.skin.label) {
                alignment = TextAnchor.MiddleCenter, padding = new RectOffset(), wordWrap = false
            };
            style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            style.fontSize = size;
            label.text = text;
            float width = style.CalcSize(label).x;
            if (width > rect.width) style.fontSize = Mathf.Max(12, Mathf.FloorToInt(size * rect.width / width));
            style.normal.textColor = color;
            GUI.Label(rect, label, style);
        }

        public void Draw(float progress, bool opening, bool leaving)
        {
            if (Event.current.type != EventType.Repaint) return;
            int depth = GUI.depth;
            Color previous = GUI.color;
            var matrix = GUI.matrix;
            GUI.depth = -50;
            float scale = Mathf.Min(Screen.width / 1440f, Screen.height / 810f);
            if (scale <= 0) { GUI.depth = depth; return; }
            float w = Screen.width / scale, h = Screen.height / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            float bars = opening ? 1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.82f,1,progress)) : 1;
            float bar = h * .107f * bars;
            Fill(0,0,w,bar,Color.black);
            Fill(0,h-bar,w,bar,Color.black);
            if (!leaving && bars > .9f)
            {
                string key = Gamepad.current != null && Keyboard.current == null ? "START" : "ESC";
                Text(new Rect(w-215,h-60,200,34),key + "   /   Bỏ qua",17,new Color(.8f,.79f,.73f));
            }

            float reveal = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,.43f,progress));
            float alpha = opening ? reveal * (1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,.81f,progress))) : reveal;
            if (alpha > 0 && veil)
            {
                GUI.color = new Color(1,1,1,alpha);
                Color ink = opening ? Gold : accent;
                float cx = w * .265f - 30 * (1-reveal);
                float cy = h * .51f;
                GUI.DrawTexture(new Rect(0,bar,w*.72f,h-2*bar),veil,ScaleMode.StretchToFill);
                float half = reveal * 186;
                Fill(cx-half, cy+38, Mathf.Max(0,half-6), 2, ink);
                Fill(cx+6, cy+38, Mathf.Max(0,half-6), 2, ink);
                Fill(cx-3,cy+36,6,6,ink);
                Text(new Rect(cx-322,cy-76,644,112),opening ? name : title,opening ? 82 : 68,ink,true);
                Text(new Rect(cx-335,cy+49,670,49),opening ? rank : line,24,Ivory);
                if (opening) Text(new Rect(220,h-bar,w-440,bar),quote,24,Ivory);
            }
            GUI.matrix = matrix;
            GUI.color = previous;
            GUI.depth = depth;
        }
    }
}
