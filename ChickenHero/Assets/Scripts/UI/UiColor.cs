using UnityEngine;

public static class UiColor
{
    public static readonly Color Play = new Color32(255, 184, 0, 255);
    public static readonly Color Spend = new Color32(67, 201, 48, 255);
    public static readonly Color Ad = new Color32(155, 89, 255, 255);
    public static readonly Color Neutral = new Color32(47, 156, 255, 255);
    public static readonly Color Combo = new Color32(245, 84, 30, 255);
    public static readonly Color Idle = new Color32(74, 92, 158, 255);
    public static readonly Color[] Grade = { new Color32(31, 163, 154, 255), Neutral, Play };
    public static readonly Color Off = new Color32(134, 142, 163, 255);

    public static Color Edge(Color plate)
    {
        Color.RGBToHSV(plate, out float h, out float s, out float v);
        return Color.HSVToRGB(h, Mathf.Min(1f, s * 1.15f), v * 0.42f);
    }

    public static Color Vivid(Color color)
    {
        Color.RGBToHSV(color, out float h, out float s, out float v);
        if (s < 0.12f && v > 0.5f) return Idle;
        if (h > 0.115f && h < 0.19f) h = 0.115f;
        else if (h >= 0.19f && h < 0.5f) v *= 0.82f;
        return Color.HSVToRGB(h, Mathf.Min(0.85f, s * 1.8f), Mathf.Min(0.96f, v));
    }
}
