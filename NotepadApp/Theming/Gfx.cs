using System.Drawing.Drawing2D;

namespace YMH219.NotepadApp.Theming;

/// <summary>Yuvarlatılmış şekil çizimi ve renk karıştırma yardımcıları.</summary>
public static class Gfx
{
    /// <summary>Köşeleri yuvarlatılmış dikdörtgen yolu üretir.</summary>
    public static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
        if (d <= 0.5f)
        {
            path.AddRectangle(rect);
            return path;
        }

        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>Yuvarlatılmış dikdörtgeni doldurur.</summary>
    public static void FillRounded(Graphics g, Color color, RectangleF rect, float radius)
    {
        if (rect.Width <= 0 || rect.Height <= 0 || color.A == 0)
        {
            return;
        }

        using GraphicsPath path = RoundedRect(rect, radius);
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    /// <summary>Yuvarlatılmış dikdörtgenin kenarını çizer.</summary>
    public static void DrawRounded(Graphics g, Color color, RectangleF rect, float radius, float width = 1f)
    {
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            return;
        }

        using GraphicsPath path = RoundedRect(rect, radius);
        using var pen = new Pen(color, width);
        g.DrawPath(pen, path);
    }

    /// <summary>İki renk arasında doğrusal karışım. <paramref name="t"/>=0 → from, 1 → to.</summary>
    public static Color Blend(Color from, Color to, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return Color.FromArgb(
            (int)Math.Round(from.A + ((to.A - from.A) * t)),
            (int)Math.Round(from.R + ((to.R - from.R) * t)),
            (int)Math.Round(from.G + ((to.G - from.G) * t)),
            (int)Math.Round(from.B + ((to.B - from.B) * t)));
    }

    /// <summary>Verilen arka plan üzerinde okunur kalacak metin rengi (koyu/açık).</summary>
    public static Color OnColor(Color background) =>
        Luminance(background) > 0.6 ? Color.FromArgb(18, 18, 22) : Color.White;

    /// <summary>Algısal parlaklık (0–1).</summary>
    public static double Luminance(Color c) => ((0.2126 * c.R) + (0.7152 * c.G) + (0.0722 * c.B)) / 255.0;

    /// <summary>Dikdörtgeni her yönden eşit miktarda daraltır.</summary>
    public static RectangleF Inset(RectangleF r, float amount) =>
        new(r.X + amount, r.Y + amount, Math.Max(0, r.Width - (2 * amount)), Math.Max(0, r.Height - (2 * amount)));
}
