using System.ComponentModel;
using YMH219.NotepadApp.Interfaces;
using YMH219.NotepadApp.Theming;

namespace YMH219.NotepadApp.Controls;

/// <summary>Hiç not seçili değilken editör alanında gösterilen boş durum ekranı.</summary>
public sealed class EmptyStateView : Control, IThemeable
{
    private readonly Font _iconFont = new(FluentIcons.FontName, 40F);
    private readonly Font _titleFont = new(UiFonts.DisplaySemibold, 15F);
    private readonly Font _subtitleFont = new(UiFonts.Text, 10F);
    private ThemePalette _palette = ThemePalette.Dark;

    /// <summary>Yeni bir boş durum görünümü oluşturur.</summary>
    public EmptyStateView()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
    }

    /// <summary>Başlık.</summary>
    [Category("Appearance"), DefaultValue("Bir not seçin")]
    public string Title { get; set; } = "Bir not seçin";

    /// <summary>Açıklama.</summary>
    [Category("Appearance"), DefaultValue("")]
    public string Subtitle { get; set; } = string.Empty;

    /// <inheritdoc />
    public void ApplyPalette(ThemePalette palette)
    {
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        BackColor = palette.Background;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _iconFont.Dispose();
            _titleFont.Dispose();
            _subtitleFont.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(_palette.Background);
        float scale = DeviceDpi / 96f;
        int cy = (int)(Height * 0.42);
        int w = Width;

        FluentIcons.Draw(g, FluentIcons.Note, _iconFont, new Rectangle(0, cy - (int)(70 * scale), w, (int)(64 * scale)),
            Gfx.Blend(_palette.Background, _palette.Accent, 0.85));
        TextRenderer.DrawText(g, Title, _titleFont, new Rectangle(0, cy, w, (int)(30 * scale)), _palette.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(g, Subtitle, _subtitleFont,
            new Rectangle((int)(24 * scale), cy + (int)(34 * scale), w - (int)(48 * scale), (int)(60 * scale)),
            _palette.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak);
    }
}
