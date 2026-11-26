using System.ComponentModel;
using System.Drawing.Drawing2D;
using YMH219.NotepadApp.Interfaces;
using YMH219.NotepadApp.Theming;

namespace YMH219.NotepadApp.Controls;

/// <summary>Renk seçicide tek bir seçenek.</summary>
/// <param name="Key">Seçenek anahtarı.</param>
/// <param name="Name">Görünen ad.</param>
/// <param name="Primary">Ana renk (daire dolgusu / kart arka planı).</param>
/// <param name="Secondary">İkincil renk (kart yüzeyi).</param>
/// <param name="Foreground">Önizleme metin rengi.</param>
/// <param name="Badge">Dairenin ortasında gösterilecek kısa metin (ör. "A" = otomatik).</param>
public sealed record SwatchItem(string Key, string Name, Color Primary, Color Secondary, Color Foreground, string? Badge = null);

/// <summary>Seçenek şekli.</summary>
public enum SwatchShape
{
    /// <summary>Renk dairesi (vurgu rengi).</summary>
    Circle,

    /// <summary>Küçük sayfa önizlemesi (zemin tonu).</summary>
    Card,
}

/// <summary>
/// Renk paleti seçicisi: üzerine gelince büyüyen daireler veya hafifçe yükselen önizleme kartları.
/// Üzerinde gezilen seçeneğin adı altta gösterilir; tıklayınca seçilir.
/// </summary>
[DefaultEvent(nameof(SelectedKeyChanged))]
public sealed class SwatchPicker : Control, IThemeable
{
    private readonly List<SwatchItem> _items = new();
    private readonly List<Tween> _hover = new();
    private readonly Tween _press = new();
    private readonly AnimationDriver _driver;
    private readonly Font _labelFont = new(UiFonts.Small, 8.75F);
    private readonly Font _badgeFont = new(UiFonts.TextSemibold, 9F);
    private readonly Font _checkFont = new(FluentIcons.FontName, 10F);
    private readonly Font _smallCheckFont = new(FluentIcons.FontName, 7F);
    private ThemePalette _palette = ThemePalette.Dark;
    private int _hoverIndex = -1;
    private int _pressedIndex = -1;
    private string? _selectedKey;

    /// <summary>Yeni bir seçici oluşturur.</summary>
    public SwatchPicker()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.UserPaint | ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        AccessibleRole = AccessibleRole.List;
        _driver = new AnimationDriver(this, OnAnimationFrame);
    }

    /// <summary>Kullanıcı farklı bir seçenek seçtiğinde tetiklenir.</summary>
    public event EventHandler? SelectedKeyChanged;

    /// <summary>Seçenek şekli.</summary>
    [Category("Appearance"), DefaultValue(SwatchShape.Circle)]
    public SwatchShape Shape { get; set; } = SwatchShape.Circle;

    /// <summary>Seçili seçeneğin anahtarı (olay tetiklemeden ayarlanır).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? SelectedKey
    {
        get => _selectedKey;
        set
        {
            _selectedKey = value;
            Invalidate();
        }
    }

    /// <summary>Kontrolün ihtiyaç duyduğu yükseklik (mantıksal piksel).</summary>
    public int PreferredLogicalHeight => Shape == SwatchShape.Circle ? 64 : 82;

    /// <inheritdoc />
    public void ApplyPalette(ThemePalette palette)
    {
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        Invalidate();
    }

    /// <summary>Seçenekleri günceller.</summary>
    public void SetItems(IEnumerable<SwatchItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _items.Clear();
        _items.AddRange(items);
        _hover.Clear();
        _hover.AddRange(_items.Select(_ => new Tween()));
        _hoverIndex = _pressedIndex = -1;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _driver.Dispose();
            _labelFont.Dispose();
            _badgeFont.Dispose();
            _checkFont.Dispose();
            _smallCheckFont.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Left or Keys.Right || base.IsInputKey(keyData);

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int index = _items.FindIndex(i => i.Key == _selectedKey);
        if (e.KeyCode == Keys.Left)
        {
            Choose(Math.Max(0, index - 1));
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Right)
        {
            Choose(Math.Min(_items.Count - 1, index + 1));
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        SetHover(HitTest(e.Location));
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHover(-1);
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        _pressedIndex = HitTest(e.Location);
        _press.Snap(0);
        _press.AnimateTo(1, 80);
        _driver.Start();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        int hit = HitTest(e.Location);
        if (hit >= 0 && hit == _pressedIndex)
        {
            Choose(hit);
        }

        _pressedIndex = -1;
        _press.AnimateTo(0, 160);
        _driver.Start();
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Color bg = Parent?.BackColor ?? _palette.Background;
        g.Clear(bg);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        for (int i = 0; i < _items.Count; i++)
        {
            SwatchItem item = _items[i];
            RectangleF r = ItemRect(i);
            double hover = _hover[i].Value;
            double press = i == _pressedIndex ? _press.Value : 0;
            bool selected = item.Key == _selectedKey;

            if (Shape == SwatchShape.Circle)
            {
                DrawCircle(g, item, r, hover, press, selected);
            }
            else
            {
                DrawCard(g, item, r, hover, press, selected);
            }
        }

        // Üzerinde gezilen (yoksa seçili) seçeneğin adı
        SwatchItem? labelItem = _hoverIndex >= 0 ? _items[_hoverIndex] : _items.FirstOrDefault(i => i.Key == _selectedKey);
        if (labelItem is not null)
        {
            float top = ItemRect(0).Bottom + Sf(8);
            TextRenderer.DrawText(g, labelItem.Name, _labelFont, new Rectangle(S(2), (int)top, Width - S(4), S(18)),
                _hoverIndex >= 0 ? _palette.Text : _palette.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        if (Focused && ShowFocusCues)
        {
            int index = _items.FindIndex(i => i.Key == _selectedKey);
            if (index >= 0)
            {
                Gfx.DrawRounded(g, _palette.Text, Gfx.Inset(ItemRect(index), -Sf(6)), Sf(Shape == SwatchShape.Circle ? 22 : 10), Sf(1));
            }
        }
    }

    private void DrawCircle(Graphics g, SwatchItem item, RectangleF r, double hover, double press, bool selected)
    {
        float grow = (float)((hover * Sf(2.5)) - (press * Sf(2)));
        RectangleF circle = Gfx.Inset(r, -grow);

        if (selected)
        {
            using var ring = new Pen(_palette.Text, Sf(2));
            g.DrawEllipse(ring, Gfx.Inset(r, -Sf(4)));
        }

        using (var fill = new SolidBrush(item.Primary))
        {
            g.FillEllipse(fill, circle);
        }

        using (var edge = new Pen(Gfx.Blend(item.Primary, _palette.Text, 0.25), Sf(1)))
        {
            g.DrawEllipse(edge, circle);
        }

        Color on = Gfx.OnColor(item.Primary);
        if (selected)
        {
            FluentIcons.Draw(g, FluentIcons.CheckMark, _checkFont, Rectangle.Round(circle), on);
        }
        else if (!string.IsNullOrEmpty(item.Badge))
        {
            TextRenderer.DrawText(g, item.Badge, _badgeFont, Rectangle.Round(circle), on,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    private void DrawCard(Graphics g, SwatchItem item, RectangleF r, double hover, double press, bool selected)
    {
        float lift = (float)((hover * Sf(3)) - (press * Sf(1.5)));
        var card = new RectangleF(r.X, r.Y - lift + Sf(3), r.Width, r.Height);

        if (hover > 0.01)
        {
            // Yükselen karta yumuşak gölge
            var shadow = new RectangleF(card.X + Sf(1), card.Y + Sf(3), card.Width - Sf(2), card.Height);
            Gfx.FillRounded(g, Color.FromArgb((int)(60 * hover), 0, 0, 0), shadow, Sf(7));
        }

        Gfx.FillRounded(g, item.Primary, card, Sf(7));
        Gfx.DrawRounded(g, Gfx.Blend(item.Primary, item.Foreground, 0.18), card, Sf(7));

        var surface = new RectangleF(card.X + Sf(9), card.Y + Sf(9), card.Width - Sf(18), card.Height - Sf(14));
        Gfx.FillRounded(g, item.Secondary, surface, Sf(4));
        Gfx.FillRounded(g, item.Foreground, new RectangleF(surface.X + Sf(6), surface.Y + Sf(7), surface.Width * 0.62f, Sf(3)), Sf(1.5));
        Gfx.FillRounded(g, Color.FromArgb(120, item.Foreground),
            new RectangleF(surface.X + Sf(6), surface.Y + Sf(14), surface.Width * 0.42f, Sf(3)), Sf(1.5));

        if (selected)
        {
            Gfx.DrawRounded(g, _palette.Accent, Gfx.Inset(card, -Sf(3)), Sf(9), Sf(2));
            var badge = new RectangleF(card.Right - Sf(12), card.Y - Sf(6), Sf(17), Sf(17));
            using (var brush = new SolidBrush(_palette.Accent))
            {
                g.FillEllipse(brush, badge);
            }

            FluentIcons.Draw(g, FluentIcons.CheckMark, _smallCheckFont, Rectangle.Round(badge), Gfx.OnColor(_palette.Accent));
        }
    }

    private RectangleF ItemRect(int index)
    {
        SizeF size = Shape == SwatchShape.Circle ? new SizeF(Sf(30), Sf(30)) : new SizeF(Sf(68), Sf(46));
        float gap = Shape == SwatchShape.Circle ? Sf(9) : Sf(10);
        return new RectangleF(Sf(5) + (index * (size.Width + gap)), Sf(5), size.Width, size.Height);
    }

    private int HitTest(Point point)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            if (Gfx.Inset(ItemRect(i), -Sf(3)).Contains(point))
            {
                return i;
            }
        }

        return -1;
    }

    private void Choose(int index)
    {
        if (index < 0 || index >= _items.Count || _items[index].Key == _selectedKey)
        {
            return;
        }

        _selectedKey = _items[index].Key;
        Invalidate();
        SelectedKeyChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SetHover(int index)
    {
        if (index == _hoverIndex)
        {
            return;
        }

        if (_hoverIndex >= 0 && _hoverIndex < _hover.Count)
        {
            _hover[_hoverIndex].AnimateTo(0, 200);
        }

        _hoverIndex = index;
        if (index >= 0)
        {
            _hover[index].AnimateTo(1, 120);
        }

        _driver.Start();
        Invalidate();
    }

    private bool OnAnimationFrame()
    {
        _press.Step();
        bool running = _press.IsRunning;
        foreach (Tween t in _hover)
        {
            t.Step();
            running |= t.IsRunning;
        }

        return running;
    }

    private float Sf(double logical) => (float)(logical * DeviceDpi / 96.0);

    private int S(double logical) => (int)Math.Round(Sf(logical));
}
