using UnityEngine;

internal static class ArcticUI
{
    internal static readonly Color DeepShadow = new Color32(0x0B, 0x19, 0x2C, 255);
    internal static readonly Color IceRock = new Color32(0x1E, 0x3A, 0x5F, 255);
    internal static readonly Color GridCyan = new Color32(0x38, 0xBD, 0xF8, 255);
    internal static readonly Color PolarSnow = new Color32(0xE2, 0xE8, 0xF0, 255);
    internal static readonly Color PlasmaCore = new Color32(0xF5, 0x9E, 0x0B, 255);
    internal static readonly Color Portal = new Color32(0x9B, 0x4D, 0xFF, 255);
    internal static readonly Color Gate = new Color32(0xE0, 0x3A, 0x3A, 255);
    internal static readonly Color Engineer = new Color32(0xF2, 0xC2, 0x30, 255);

    internal static float Scale(float width, float height) =>
        Mathf.Min(1.35f, Screen.width / width, Screen.height / height);

    internal static Matrix4x4 Matrix(float scale) =>
        Matrix4x4.Scale(new Vector3(scale, scale, 1f));

    internal static Color Alpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    internal static void Fill(Rect area, Color color) =>
        GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);

    internal static void Panel(Rect area, Color accent, float opacity = 0.94f)
    {
        Fill(area, Alpha(DeepShadow, opacity));
        Fill(new Rect(area.x, area.y, area.width, 1f), Alpha(accent, 0.78f));
    }

    internal static void Bar(Rect area, float ratio, Color color)
    {
        Fill(area, IceRock);
        area.width *= Mathf.Clamp01(ratio);
        Fill(area, color);
    }

    internal static GUIStyle Label(int size, TextAnchor alignment, bool bold = false) =>
        new GUIStyle(GUI.skin.label)
        {
            fontSize = size, alignment = alignment, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal
        };

    internal static GUIStyle ButtonStyle(int size)
    {
        var style = new GUIStyle
        {
            fontSize = size, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter
        };
        style.normal.textColor = style.focused.textColor = PolarSnow;
        style.hover.textColor = style.active.textColor = GridCyan;
        return style;
    }

    internal static bool Button(Rect area, string caption, GUIStyle style, Color accent, bool selected = false)
    {
        bool hover = area.Contains(Event.current.mousePosition);
        Fill(area, selected ? Alpha(accent, 0.27f) : hover ? Color.Lerp(IceRock, accent, 0.20f) : IceRock);
        Fill(new Rect(area.x, area.y, area.width, 2f), Alpha(accent, selected || hover ? 1f : 0.55f));
        return GUI.Button(area, caption, style);
    }
}
