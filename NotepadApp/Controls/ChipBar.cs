using System.ComponentModel;
using System.Drawing.Drawing2D;
using YMH219.NotepadApp.Interfaces;
using YMH219.NotepadApp.Theming;

namespace YMH219.NotepadApp.Controls;

/// <summary>
/// Kategori filtresi için yatay kaydırılabilir "çip" (hap) çubuğu.
/// </summary>
/// <remarks>
/// Açılır liste (ComboBox) yerine tek dokunuşla filtre seçimi sağlar. Seçim vurgusu
/// bir çipten diğerine kayarak ve genişliğini değiştirerek gider; yazı rengi vurgunun
/// çipin üzerine ne kadar bindiğine göre yumuşakça değişir. Taşma varsa kenarlarda
/// solma efekti görünür; tekerlek, yatay dokunmatik yüzey ve parmakla kaydırılabilir.
/// </remarks>
[DefaultEvent(nameof(SelectedIndexChanged))]
public sealed class ChipBar : Control, IThemeable
{
    private const int WmMouseHWheel = 0x020E;

    private readonly List<string> _items = new();
    private readonly List<Tween> _hover = new();
    private readonly List<RectangleF> _layout = new();
    private readonly KineticScroller _scroller = new();
    private readonly Tween _selX = new();
    private readonly Tween _selW = new();
    private readonly Tween _press = new();
    private readonly AnimationDriver _driver;

    private ThemePalette _palette = ThemePalette.Dark;
    private int _selectedIndex = -1;
    private int _hoverIndex = -1;
    private int _pressedIndex = -1;
    private bool _pointerDown;

    /// <summary>Yeni bir çip çubuğu oluşturur.</summary>
    public ChipBar()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        TabStop = true;
        AccessibleRole = AccessibleRole.PageTabList;
        Font = new Font(UiFonts.Text, 9F);
        _driver = new AnimationDriver(this, OnAnimationFrame);
    }

    /// <summary>Kullanıcı farklı bir çip seçtiğinde tetiklenir.</summary>
    public event EventHandler? SelectedIndexChanged;

    /// <summary>Seçili sıra.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex => _selectedIndex;

    /// <summary>Seçili çipin metni.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? SelectedItem => _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null;

    /// <inheritdoc />
    public void ApplyPalette(ThemePalette palette)
    {
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        Invalidate();
    }

    /// <summary>Çipleri günceller (olay tetiklemez). Önceki seçim metin olarak korunur.</summary>
    /// <param name="items">Çip metinleri.</param>
    /// <param name="selectItem">Seçili kalması istenen metin; bulunamazsa ilk çip seçilir.</param>
    public void SetItems(IEnumerable<string> items, string? selectItem)
    {
        ArgumentNullException.ThrowIfNull(items);
        _items.Clear();
        _items.AddRange(items);
        _hover.Clear();
        _hover.AddRange(_items.Select(_ => new Tween()));
        _hoverIndex = _pressedIndex = -1;

        _selectedIndex = selectItem is null
            ? -1
            : _items.FindIndex(i => string.Equals(i, selectItem, StringComparison.CurrentCultureIgnoreCase));
        if (_selectedIndex < 0 && _items.Count > 0)
        {
            _selectedIndex = 0;
        }

        RebuildLayout();
        Invalidate();
    }

    /// <summary>Bir çipi seçer; vurgu kayarak yeni çipe gider.</summary>
    public void SelectChip(int index, bool raiseEvent = true)
    {
        if (index < 0 || index >= _items.Count || index == _selectedIndex)
        {
            return;
        }

        _selectedIndex = index;
        _selX.AnimateTo(_layout[index].X, 280, Easing.OutCubic);
        _selW.AnimateTo(_layout[index].Width, 280, Easing.OutCubic);
        EnsureVisible(index);
        _driver.Start();
        if (raiseEvent)
        {
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _driver.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        RebuildLayout();
    }

    /// <inheritdoc />
    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        RebuildLayout();
    }

    /// <inheritdoc />
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        RebuildLayout();
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Left or Keys.Right || base.IsInputKey(keyData);

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Left)
        {
            SelectChip(_selectedIndex - 1);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Right)
        {
            SelectChip(_selectedIndex + 1);
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        Capture = true;
        _pointerDown = true;
        _scroller.PointerDown(e.X);
        _pressedIndex = HitTest(e.Location);
        _press.Snap(0);
        _press.AnimateTo(1, 90);
        _driver.Start();
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_pointerDown && e.Button == MouseButtons.Left &&
            _scroller.PointerMove(e.X, SystemInformation.DragSize.Width * 1.5))
        {
            _pressedIndex = -1;
            SetHover(-1);
            Invalidate();
            return;
        }

        SetHover(HitTest(e.Location));
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        Capture = false;
        if (!_pointerDown)
        {
            return;
        }

        _pointerDown = false;
        bool wasDrag = _scroller.PointerUp();
        int pressed = _pressedIndex;
        _pressedIndex = -1;
        _press.AnimateTo(0, 160);
        _driver.Start();

        int hit = HitTest(e.Location);
        if (!wasDrag && hit >= 0 && hit == pressed)
        {
            Focus();
            SelectChip(hit);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHover(-1);
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (e is HandledMouseEventArgs handled)
        {
            handled.Handled = true;
        }

        _scroller.ScrollBy(-e.Delta / 120.0 * Sf(70), 220);
        _driver.Start();
    }

    /// <inheritdoc />
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmMouseHWheel)
        {
            // Hassas dokunmatik yüzeyde iki parmakla yatay kaydırma.
            int delta = (short)(((long)m.WParam >> 16) & 0xFFFF);
            _scroller.ScrollBy(delta / 120.0 * Sf(70), 160);
            _driver.Start();
            m.Result = (IntPtr)1;
            return;
        }

        base.WndProc(ref m);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        ThemePalette p = _palette;
        Color bg = Parent?.BackColor ?? p.Background;
        g.Clear(bg);
        if (_items.Count == 0)
        {
            return;
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        float offset = (float)_scroller.Offset;

        // 1) Çip zeminleri
        for (int i = 0; i < _items.Count; i++)
        {
            RectangleF r = Shift(_layout[i], offset);
            if (r.Right < 0 || r.Left > ClientSize.Width)
            {
                continue;
            }

            double press = i == _pressedIndex ? _press.Value : 0;
            Color fill = Gfx.Blend(bg, p.Text, 0.06 + (0.05 * _hover[i].Value) + (0.04 * press));
            Gfx.FillRounded(g, fill, Gfx.Inset(r, (float)(press * Sf(1))), r.Height / 2);
        }

        // 2) Kayan seçim hapı
        RectangleF sel = RectangleF.Empty;
        if (_selectedIndex >= 0)
        {
            RectangleF baseRect = _layout[_selectedIndex];
            sel = new RectangleF((float)_selX.Value - offset, baseRect.Y, (float)_selW.Value, baseRect.Height);
            Gfx.FillRounded(g, p.Accent, sel, sel.Height / 2);
        }

        // 3) Metinler: vurgu üzerine bindikçe renk değişir.
        Color onAccent = Gfx.OnColor(p.Accent);
        for (int i = 0; i < _items.Count; i++)
        {
            RectangleF r = Shift(_layout[i], offset);
            if (r.Right < 0 || r.Left > ClientSize.Width)
            {
                continue;
            }

            float overlap = Math.Max(0, Math.Min(r.Right, sel.Right) - Math.Max(r.Left, sel.Left));
            Color color = Gfx.Blend(p.Text, onAccent, overlap / Math.Max(1, r.Width));
            TextRenderer.DrawText(g, _items[i], Font, Rectangle.Round(r), color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        // 4) Taşma göstergesi: kenarlarda solma
        float fade = Sf(28);
        if (offset > 0.5f)
        {
            using var brush = new LinearGradientBrush(new RectangleF(-1, 0, fade + 1, ClientSize.Height),
                bg, Color.FromArgb(0, bg), LinearGradientMode.Horizontal);
            g.FillRectangle(brush, 0, 0, fade, ClientSize.Height);
        }

        if (offset < _scroller.Max - 0.5)
        {
            float x = ClientSize.Width - fade;
            using var brush = new LinearGradientBrush(new RectangleF(x - 1, 0, fade + 1, ClientSize.Height),
                Color.FromArgb(0, bg), bg, LinearGradientMode.Horizontal);
            g.FillRectangle(brush, x, 0, fade, ClientSize.Height);
        }

        if (Focused && ShowFocusCues && _selectedIndex >= 0)
        {
            Gfx.DrawRounded(g, p.Text, Gfx.Inset(sel, -Sf(2)), (sel.Height / 2) + Sf(2), Sf(1.5));
        }
    }

    private bool OnAnimationFrame()
    {
        _scroller.Step();
        _selX.Step();
        _selW.Step();
        _press.Step();
        bool hover = false;
        foreach (Tween t in _hover)
        {
            t.Step();
            hover |= t.IsRunning;
        }

        return hover || _scroller.IsAnimating || _selX.IsRunning || _selW.IsRunning || _press.IsRunning;
    }

    private void RebuildLayout()
    {
        _layout.Clear();
        float height = Sf(28);
        float y = (ClientSize.Height - height) / 2f;
        float x = Sf(1);
        foreach (string item in _items)
        {
            float w = TextRenderer.MeasureText(item, Font, Size.Empty, TextFormatFlags.NoPadding).Width + Sf(26);
            _layout.Add(new RectangleF(x, y, w, height));
            x += w + Sf(6);
        }

        float contentWidth = _layout.Count == 0 ? 0 : _layout[^1].Right + Sf(1);
        _scroller.Max = Math.Max(0, contentWidth - ClientSize.Width);

        if (_selectedIndex >= 0 && _selectedIndex < _layout.Count)
        {
            _selX.Snap(_layout[_selectedIndex].X);
            _selW.Snap(_layout[_selectedIndex].Width);
        }
    }

    private void EnsureVisible(int index)
    {
        RectangleF r = _layout[index];
        float margin = Sf(28);
        if (r.Left - margin < _scroller.Target)
        {
            _scroller.ScrollTo(r.Left - margin, 260);
        }
        else if (r.Right + margin > _scroller.Target + ClientSize.Width)
        {
            _scroller.ScrollTo(r.Right + margin - ClientSize.Width, 260);
        }
    }

    private int HitTest(Point point)
    {
        float x = point.X + (float)_scroller.Offset;
        for (int i = 0; i < _layout.Count; i++)
        {
            if (x >= _layout[i].Left && x <= _layout[i].Right &&
                point.Y >= _layout[i].Top && point.Y <= _layout[i].Bottom)
            {
                return i;
            }
        }

        return -1;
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
            _hover[index].AnimateTo(1, 110);
        }

        _driver.Start();
    }

    private static RectangleF Shift(RectangleF r, float offset) => new(r.X - offset, r.Y, r.Width, r.Height);

    private float Sf(double logical) => (float)(logical * DeviceDpi / 96.0);
}
