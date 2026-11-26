using System.ComponentModel;
using System.Drawing.Drawing2D;
using YMH219.NotepadApp.Interfaces;
using YMH219.NotepadApp.Theming;

namespace YMH219.NotepadApp.Controls;

/// <summary>
/// İçindeki giriş kutusuna Windows 11 görünümü veren, köşeleri yuvarlak kap (container).
/// </summary>
/// <remarks>
/// Standart TextBox'ın düz, köşeli kenarlığının yerine geçer: üzerine gelince kenarlık
/// belirginleşir, odaklanınca alttaki vurgu çizgisi ortadan iki yana doğru açılır
/// (WinUI TextBox davranışı). İsteğe bağlı olarak solda bir ikon gösterir.
/// Kabın herhangi bir yerine tıklamak içindeki kutuya odaklanır (geniş dokunma alanı).
/// </remarks>
public class RoundedPanel : Panel, IThemeable
{
    private readonly Tween _focus = new();
    private readonly Tween _hover = new();
    private readonly AnimationDriver _driver;
    private readonly Font _glyphFont = new(FluentIcons.FontName, 10F);
    private string? _glyph;

    /// <summary>Yeni bir kap oluşturur.</summary>
    public RoundedPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        _driver = new AnimationDriver(this, OnAnimationFrame);
    }

    /// <summary>Köşe yarıçapı (mantıksal piksel).</summary>
    [Category("Appearance"), DefaultValue(6)]
    public int CornerRadius { get; set; } = 6;

    /// <summary>Solda gösterilecek Fluent ikon karakteri (isteğe bağlı).</summary>
    [Category("Appearance"), DefaultValue(null)]
    public string? Glyph
    {
        get => _glyph;
        set
        {
            _glyph = value;
            Invalidate();
        }
    }

    /// <summary>Odakta alt vurgu çizgisi gösterilsin mi? (Kapalıysa kenarlık vurgulanır.)</summary>
    [Category("Appearance"), DefaultValue(true)]
    public bool UnderlineOnFocus { get; set; } = true;

    /// <summary>Kutu dolgu rengi.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = Color.FromArgb(36, 38, 45);

    /// <summary>Kenarlık rengi.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BorderColor { get; set; } = Color.FromArgb(58, 61, 72);

    /// <summary>Odak vurgu rengi.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color AccentColor { get; set; } = Color.FromArgb(139, 108, 255);

    /// <summary>İkon rengi.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color GlyphColor { get; set; } = Color.Gray;

    /// <inheritdoc />
    public void ApplyPalette(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        BackColor = palette.Background;
        FillColor = palette.Surface;
        BorderColor = palette.Border;
        AccentColor = palette.Accent;
        GlyphColor = palette.TextMuted;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _driver.Dispose();
            _glyphFont.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <inheritdoc />
    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        Animate(_focus, 1, 180);
    }

    /// <inheritdoc />
    protected override void OnLeave(EventArgs e)
    {
        base.OnLeave(e);
        Animate(_focus, 0, 220);
    }

    /// <inheritdoc />
    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (e.Control is not null)
        {
            e.Control.MouseEnter += (_, _) => Animate(_hover, 1, 120);
            e.Control.MouseLeave += (_, _) => Animate(_hover, IsCursorInside() ? 1 : 0, 200);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        Animate(_hover, 1, 120);
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        Animate(_hover, IsCursorInside() ? 1 : 0, 200);
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (Controls.Count > 0)
        {
            Controls[0].Focus();
        }
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float scale = DeviceDpi / 96f;
        float radius = CornerRadius * scale;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        double focus = _focus.Value;

        Gfx.FillRounded(g, FillColor, rect, radius);

        Color border = Gfx.Blend(BorderColor, GlyphColor, 0.45 * _hover.Value * (1 - focus));
        border = Gfx.Blend(border, AccentColor, focus * (UnderlineOnFocus ? 0.3 : 0.8));
        Gfx.DrawRounded(g, border, rect, radius);

        if (UnderlineOnFocus && focus > 0.01)
        {
            using GraphicsPath clip = Gfx.RoundedRect(rect, radius);
            g.SetClip(clip);
            float w = (float)(rect.Width * focus);
            float h = 2 * scale;
            using var brush = new SolidBrush(AccentColor);
            g.FillRectangle(brush, rect.X + ((rect.Width - w) / 2), rect.Bottom - h, w, h + 1);
            g.ResetClip();
        }

        if (!string.IsNullOrEmpty(_glyph) && Padding.Left > 0)
        {
            var glyphRect = new Rectangle(0, 0, Padding.Left, Height);
            FluentIcons.Draw(g, _glyph, _glyphFont, glyphRect, Gfx.Blend(GlyphColor, AccentColor, focus));
        }
    }

    private bool IsCursorInside() => IsHandleCreated && ClientRectangle.Contains(PointToClient(Cursor.Position));

    private void Animate(Tween tween, double target, double ms)
    {
        tween.AnimateTo(target, ms);
        _driver.Start();
    }

    private bool OnAnimationFrame()
    {
        _focus.Step();
        _hover.Step();
        return _focus.IsRunning || _hover.IsRunning;
    }
}
