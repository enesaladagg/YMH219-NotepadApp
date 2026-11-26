using System.Drawing.Imaging;
using System.Drawing.Text;

namespace YMH219.NotepadApp.Theming;

/// <summary>
/// Windows 11'in kendi ikon yazı tipi (Segoe Fluent Icons) ile ikon üretir.
/// Windows 10'da Segoe MDL2 Assets'e düşer. Ek resim dosyası gerekmez, her DPI'da keskindir.
/// </summary>
public static class FluentIcons
{
    public const string Add = "";
    public const string Pin = "";
    public const string Unpin = "";
    public const string Undo = "";
    public const string Delete = "";
    public const string Export = "";
    public const string Theme = "";
    public const string Search = "";
    public const string Tag = "";
    public const string Folder = "";
    public const string Note = "";
    public const string CheckMark = "";

    /// <summary>Kullanılabilir ikon yazı tipinin adı.</summary>
    public static string FontName { get; } = Resolve();

    /// <summary>İkonu verilen piksel boyutunda şeffaf bir bitmap'e çizer.</summary>
    public static Bitmap Render(string glyph, int sizePx, Color color)
    {
        var bitmap = new Bitmap(sizePx, sizePx, PixelFormat.Format32bppArgb);
        using Graphics g = Graphics.FromImage(bitmap);
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        using var font = new Font(FontName, sizePx * 0.8f, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(color);
        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
        };
        g.DrawString(glyph, font, brush, new RectangleF(0, 0, sizePx, sizePx), format);
        return bitmap;
    }

    /// <summary>İkonu verilen alanın ortasına çizer.</summary>
    public static void Draw(Graphics g, string glyph, Font font, Rectangle bounds, Color color) =>
        TextRenderer.DrawText(g, glyph, font, bounds, color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

    private static string Resolve()
    {
        using var fonts = new InstalledFontCollection();
        return fonts.Families.Any(f => f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
    }
}

/// <summary>Windows 11 tipografisi (Segoe UI Variable); yoksa Segoe UI.</summary>
public static class UiFonts
{
    /// <summary>Gövde metni ailesi.</summary>
    public static string Text { get; } = Pick("Segoe UI Variable Text", "Segoe UI");

    /// <summary>Kalın gövde metni ailesi.</summary>
    public static string TextSemibold { get; } = Pick("Segoe UI Variable Text Semibold", "Segoe UI Semibold");

    /// <summary>Büyük başlık ailesi.</summary>
    public static string DisplaySemibold { get; } = Pick("Segoe UI Variable Display Semib", "Segoe UI Semibold");

    /// <summary>Küçük metin ailesi.</summary>
    public static string Small { get; } = Pick("Segoe UI Variable Small", "Segoe UI");

    private static string Pick(string preferred, string fallback)
    {
        using var fonts = new InstalledFontCollection();
        return fonts.Families.Any(f => f.Name == preferred) ? preferred : fallback;
    }
}
