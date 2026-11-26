using System.ComponentModel;
using System.Drawing.Drawing2D;
using YMH219.NotepadApp.Interfaces;
using YMH219.NotepadApp.Theming;

namespace YMH219.NotepadApp.Controls;

/// <summary>
/// Fluent tarzı, ikonlu ve animasyonlu buton.
/// </summary>
/// <remarks>
/// Üzerine gelince renk yumuşakça değişir; basınca buton hafifçe içe göçer
/// (dokunmatikte parmağın altında anında görsel geri bildirim). Klavyeyle
/// Space/Enter ile de çalışır ve odak halkası gösterir.
/// </remarks>
[DefaultEvent(nameof(Click))]
public sealed class ModernButton : Control, IThemeable
{
    private readonly Tween _hover = new();
    private readonly Tween _press = new();
    private readonly AnimationDriver _driver;
    private readonly Font _iconFont = new(FluentIcons.FontName, 11F);
    private ThemePalette _palette = ThemePalette.Dark;
    private string _glyph = FluentIcons.Add;

    /// <summary>Yeni bir buton oluşturur.</summary>
    public ModernButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.UserPaint | ControlStyles.Selectable | ControlStyles.StandardClick, true);
        SetStyle(ControlStyles.StandardDoubleClick, false);
        TabStop = true;
        Cursor = Cursors.Hand;
        AccessibleRole = AccessibleRole.PushButton;
        _driver = new AnimationDriver(this, OnAnimationFrame);
    }

    /// <summary>Butonda gösterilecek Fluent ikon karakteri.</summary>
    [Category("Appearance"), DefaultValue("")]
    public string Glyph
    {
        get => _glyph;
        set
        {
            _glyph = value ?? string.Empty;
            Invalidate();
        }
    }

    /// <summary><c>true</c> ise vurgu rengiyle dolu (birincil eylem) çizilir.</summary>
    [Category("Appearance"), DefaultValue(true)]
    public bool IsAccent { get; set; } = true;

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
            _driver.Dispose();
            _iconFont.Dispose();
        }

        base.Dispose(disposing);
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
        Animate(_hover, 0, 220);
        Animate(_press, 0, 160);
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            Animate(_press, 1, 70);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        Animate(_press, 0, 200);
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) => keyData == Keys.Enter || base.IsInputKey(keyData);

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            Animate(_press, 1, 70);
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            Animate(_press, 0, 200);
            OnClick(EventArgs.Empty);
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        ThemePalette p = _palette;
        g.Clear(p.Background);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float scale = DeviceDpi / 96f;
        var rect = Gfx.Inset(new RectangleF(0, 0, Width - 1, Height - 1), (float)(_press.Value * 1.5 * scale));

        Color rest = IsAccent ? p.Accent : Gfx.Blend(p.Background, p.Text, 0.06);
        Color hover = IsAccent ? Gfx.Blend(p.Accent, p.Background, 0.12) : Gfx.Blend(p.Background, p.Text, 0.11);
        Color fill = Gfx.Blend(rest, hover, _hover.Value);
        fill = Gfx.Blend(fill, p.Background, _press.Value * 0.2);
        if (!Enabled)
        {
            fill = Gfx.Blend(p.Background, p.Text, 0.05);
        }

        Gfx.FillRounded(g, fill, rect, 6 * scale);

        Color fg = !Enabled ? p.TextMuted : IsAccent ? Gfx.OnColor(p.Accent) : p.Text;
        FluentIcons.Draw(g, _glyph, _iconFont, Rectangle.Round(rect), fg);

        if (Focused && ShowFocusCues)
        {
            Gfx.DrawRounded(g, p.Text, Gfx.Inset(rect, 1.5f * scale), 5 * scale, 1.5f * scale);
        }
    }

    private void Animate(Tween tween, double target, double ms)
    {
        tween.AnimateTo(target, ms);
        _driver.Start();
    }

    private bool OnAnimationFrame()
    {
        _hover.Step();
        _press.Step();
        return _hover.IsRunning || _press.IsRunning;
    }
}
