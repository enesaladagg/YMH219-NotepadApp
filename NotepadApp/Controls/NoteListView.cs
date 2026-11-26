using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Text;
using YMH219.NotepadApp.Interfaces;
using YMH219.NotepadApp.Models;
using YMH219.NotepadApp.Theming;

namespace YMH219.NotepadApp.Controls;

/// <summary>Seçim değişikliği olay verisi.</summary>
public sealed class SelectionChangedEventArgs : EventArgs
{
    /// <summary>Yeni olay verisi oluşturur.</summary>
    public SelectionChangedEventArgs(int oldIndex, int newIndex)
    {
        OldIndex = oldIndex;
        NewIndex = newIndex;
    }

    /// <summary>Önceki seçili sıra (-1: yok).</summary>
    public int OldIndex { get; }

    /// <summary>Yeni seçili sıra (-1: yok).</summary>
    public int NewIndex { get; }
}

/// <summary>
/// Notları kart olarak gösteren, tamamen özel çizilmiş ve animasyonlu liste.
/// </summary>
/// <remarks>
/// Standart ListBox'ın yerini alır. Özellikler:
/// <list type="bullet">
/// <item>Üzerine gelince yumuşak açılan arka plan (hover fade), basınca içe göçme efekti.</item>
/// <item>Seçim vurgusu ve vurgu çubuğu bir öğeden diğerine kayarak gider.</item>
/// <item>Sıralama değişince (sabitleme, düzenleme) kartlar yeni yerlerine kayar; silinince boşluk kapanır.</item>
/// <item>Arama/filtrede kartlar sırayla aşağıdan belirir (staggered entrance).</item>
/// <item>Yumuşak tekerlek kaydırma, dokunmatik sürükleme + momentum + lastik bant.</item>
/// <item>Windows 11 tarzı, yalnızca kaydırırken beliren ince kaydırma çubuğu.</item>
/// </list>
/// </remarks>
[DefaultEvent(nameof(SelectionChanged))]
public sealed class NoteListView : Control, IThemeable
{
    private const int ItemHeightLogical = 74;
    private const int GapLogical = 4;
    private const int PadLogical = 4;
    private const int EntryItemMs = 260;
    private const int EntryStaggerMs = 24;
    private const int EntryMaxStagger = 12;

    private readonly List<ItemState> _items = new();
    private readonly AnimationDriver _driver;
    private readonly KineticScroller _scroller = new();
    private readonly Tween _selDelta = new();
    private readonly Tween _selAlpha = new();
    private readonly Tween _press = new();
    private readonly Tween _barOpacity = new();
    private readonly Tween _barWidth = new(3);
    private readonly System.Windows.Forms.Timer _barHideTimer = new() { Interval = 1100 };
    private readonly Stopwatch _entryClock = new();
    private readonly Font _titleFont = new(UiFonts.TextSemibold, 10.5F);
    private readonly Font _previewFont = new(UiFonts.Text, 9F);
    private readonly Font _metaFont = new(UiFonts.Small, 8F);
    private readonly Font _iconFont = new(FluentIcons.FontName, 9F);
    private readonly Font _emptyIconFont = new(FluentIcons.FontName, 26F);

    private ThemePalette _palette = ThemePalette.Dark;
    private string _emptyText = "Not bulunamadı";
    private int _selectedIndex = -1;
    private int _hoverIndex = -1;
    private int _pressedIndex = -1;
    private double _selDeltaStart;
    private bool _entryRunning;
    private bool _pointerDown;
    private bool _barHover;
    private bool _barDragging;
    private int _barDragStartY;
    private double _barDragStartOffset;

    /// <summary>Yeni bir liste oluşturur.</summary>
    public NoteListView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        TabStop = true;
        AccessibleRole = AccessibleRole.List;
        _driver = new AnimationDriver(this, OnAnimationFrame);
        _barHideTimer.Tick += (_, _) =>
        {
            _barHideTimer.Stop();
            if (!_barHover && !_barDragging)
            {
                _barOpacity.AnimateTo(0, 350);
                _driver.Start();
            }
        };
    }

    /// <summary>Kullanıcı bir notu seçtiğinde tetiklenir.</summary>
    public event EventHandler<SelectionChangedEventArgs>? SelectionChanged;

    /// <summary>Liste odaktayken Delete tuşuna basıldığında tetiklenir.</summary>
    public event EventHandler? DeleteRequested;

    /// <summary>Enter veya çift tıklama ile bir not "açıldığında" tetiklenir.</summary>
    public event EventHandler? ItemActivated;

    /// <summary>Seçili not.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Note? SelectedNote => _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex].Note : null;

    /// <summary>Seçili sıra (-1: yok).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex => _selectedIndex;

    /// <summary>Listedeki not sayısı.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Count => _items.Count;

    /// <summary>Liste boşken gösterilecek metin.</summary>
    [Category("Appearance"), DefaultValue("Not bulunamadı")]
    public string EmptyText
    {
        get => _emptyText;
        set
        {
            _emptyText = value ?? string.Empty;
            Invalidate();
        }
    }

    private int ItemHeight => S(ItemHeightLogical);

    private int Stride => S(ItemHeightLogical + GapLogical);

    private int Pad => S(PadLogical);

    private int ContentHeight => _items.Count == 0 ? 0 : (Pad * 2) + (_items.Count * Stride) - S(GapLogical);

    private bool HasOverflow => _scroller.Max > 0;

    /// <inheritdoc />
    public void ApplyPalette(ThemePalette palette)
    {
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        BackColor = palette.Background;
        Invalidate();
    }

    /// <summary>Listeyi yeni notlarla günceller. Bu metot <see cref="SelectionChanged"/> tetiklemez.</summary>
    /// <param name="notes">Gösterilecek notlar (sıralı).</param>
    /// <param name="selectedId">Seçili tutulacak notun kimliği.</param>
    /// <param name="animateEntry">
    /// <c>true</c>: tüm kartlar sırayla belirir (filtre değişimi).
    /// <c>false</c>: yalnızca yer değiştiren kartlar kayar (düzenleme, sabitleme, silme).
    /// </param>
    public void SetItems(IReadOnlyList<Note> notes, Guid? selectedId, bool animateEntry)
    {
        ArgumentNullException.ThrowIfNull(notes);

        var previous = new Dictionary<Guid, (ItemState State, int Index)>();
        for (int i = 0; i < _items.Count; i++)
        {
            previous[_items[i].Note.Id] = (_items[i], i);
        }

        _items.Clear();
        for (int i = 0; i < notes.Count; i++)
        {
            Note note = notes[i];
            ItemState state;
            if (previous.TryGetValue(note.Id, out var old))
            {
                state = old.State;
                if (!animateEntry && old.Index != i)
                {
                    // FLIP: eski konumdan yeni konuma kaydır.
                    state.Offset.Snap(state.Offset.Value + ((old.Index - i) * Stride));
                    state.Offset.AnimateTo(0, 300, Easing.OutCubic);
                }
            }
            else
            {
                state = new ItemState();
                if (!animateEntry && previous.Count > 0)
                {
                    state.Appear.Snap(0);
                    state.Appear.AnimateTo(1, 260);
                    state.Offset.Snap(-S(10));
                    state.Offset.AnimateTo(0, 300);
                }
            }

            state.Note = note;
            state.RefreshPreview();
            state.Hover.Snap(0);
            if (animateEntry)
            {
                state.Offset.Snap(0);
                state.Appear.Snap(1);
            }

            _items.Add(state);
        }

        _pressedIndex = -1;
        _hoverIndex = -1;
        _selectedIndex = selectedId is Guid id ? _items.FindIndex(s => s.Note.Id == id) : -1;
        _selDelta.Snap(0);
        _selAlpha.Snap(_selectedIndex >= 0 ? 1 : 0);
        UpdateScrollRange();

        if (animateEntry)
        {
            _scroller.Snap(0);
            _entryRunning = AnimationClock.Enabled && _items.Count > 0;
            _entryClock.Restart();
        }

        UpdateHoverFromCursor();
        _driver.Start();
        Invalidate();
    }

    /// <summary>Verilen kimlikte bir not listede var mı?</summary>
    public bool Contains(Guid id) => _items.Exists(s => s.Note.Id == id);

    /// <summary>Belirli bir sırayı seçer; vurgu eski öğeden yenisine kayar.</summary>
    /// <param name="index">Seçilecek sıra (-1: seçimi kaldır).</param>
    /// <param name="raiseEvent"><see cref="SelectionChanged"/> tetiklensin mi?</param>
    public void SelectIndex(int index, bool raiseEvent = true)
    {
        index = _items.Count == 0 ? -1 : Math.Clamp(index, -1, _items.Count - 1);
        if (index == _selectedIndex)
        {
            return;
        }

        int old = _selectedIndex;
        if (old >= 0 && index >= 0)
        {
            _selDeltaStart = ItemTop(old) - ItemTop(index) + _selDelta.Value;
            _selDelta.Snap(_selDeltaStart);
            _selDelta.AnimateTo(0, 260, Easing.OutCubic);
        }
        else
        {
            _selDelta.Snap(0);
        }

        _selAlpha.AnimateTo(index >= 0 ? 1 : 0, 160);
        _selectedIndex = index;
        if (index >= 0)
        {
            EnsureVisible(index);
        }

        _driver.Start();
        Invalidate();
        if (raiseEvent)
        {
            SelectionChanged?.Invoke(this, new SelectionChangedEventArgs(old, index));
        }
    }

    /// <summary>Seçimi göreli olarak taşır (klavye / Ctrl+Tab).</summary>
    public void MoveSelection(int delta)
    {
        if (_items.Count == 0)
        {
            return;
        }

        int start = _selectedIndex >= 0 ? _selectedIndex : (delta > 0 ? -1 : _items.Count);
        SelectIndex(Math.Clamp(start + delta, 0, _items.Count - 1));
    }

    /// <summary>Öğe görünür değilse yumuşakça kaydırarak görünür yapar.</summary>
    public void EnsureVisible(int index)
    {
        if (index < 0 || index >= _items.Count)
        {
            return;
        }

        int top = ItemTop(index) - Pad;
        int bottom = ItemTop(index) + ItemHeight + Pad;
        if (top < _scroller.Target)
        {
            _scroller.ScrollTo(top, 240);
        }
        else if (bottom > _scroller.Target + ClientSize.Height)
        {
            _scroller.ScrollTo(bottom - ClientSize.Height, 240);
        }

        _driver.Start();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _driver.Dispose();
            _barHideTimer.Dispose();
            _titleFont.Dispose();
            _previewFont.Dispose();
            _metaFont.Dispose();
            _iconFont.Dispose();
            _emptyIconFont.Dispose();
        }

        base.Dispose(disposing);
    }

    // ───────────────────────── Girdi ─────────────────────────

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown
        || base.IsInputKey(keyData);

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Modifiers != Keys.None)
        {
            return;
        }

        int page = Math.Max(1, ClientSize.Height / Math.Max(1, Stride));
        switch (e.KeyCode)
        {
            case Keys.Up: MoveSelection(-1); break;
            case Keys.Down: MoveSelection(1); break;
            case Keys.PageUp: MoveSelection(-page); break;
            case Keys.PageDown: MoveSelection(page); break;
            case Keys.Home: SelectIndex(0); break;
            case Keys.End: SelectIndex(_items.Count - 1); break;
            case Keys.Enter: ItemActivated?.Invoke(this, EventArgs.Empty); break;
            case Keys.Delete: DeleteRequested?.Invoke(this, EventArgs.Empty); break;
            default: return;
        }

        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        Capture = true;
        if (HasOverflow && IsOverBar(e.X))
        {
            _barDragging = true;
            _barDragStartY = e.Y;
            _barDragStartOffset = _scroller.Offset;
            ShowBar();
            return;
        }

        _pointerDown = true;
        _scroller.PointerDown(e.Y);
        _pressedIndex = HitTest(e.Location);
        _press.Snap(0);
        _press.AnimateTo(1, 90);
        _driver.Start();
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_barDragging)
        {
            RectangleF thumb = ThumbRect();
            float track = ClientSize.Height - S(8);
            double ratio = _scroller.Max / Math.Max(1, track - thumb.Height);
            _scroller.Snap(_barDragStartOffset + ((e.Y - _barDragStartY) * ratio));
            Invalidate();
            return;
        }

        if (_pointerDown && e.Button == MouseButtons.Left &&
            _scroller.PointerMove(e.Y, SystemInformation.DragSize.Height * 1.5))
        {
            if (_pressedIndex >= 0)
            {
                _pressedIndex = -1;
                _press.AnimateTo(0, 120);
            }

            SetHover(-1);
            ShowBar();
            _driver.Start();
            Invalidate();
            return;
        }

        bool overBar = HasOverflow && IsOverBar(e.X);
        if (overBar != _barHover)
        {
            _barHover = overBar;
            _barWidth.AnimateTo(overBar ? 7 : 3, 160);
            if (overBar)
            {
                ShowBar();
            }
            else
            {
                RestartBarHide();
            }

            _driver.Start();
        }

        SetHover(overBar ? -1 : HitTest(e.Location));
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        Capture = false;
        if (_barDragging)
        {
            _barDragging = false;
            RestartBarHide();
            return;
        }

        if (!_pointerDown)
        {
            return;
        }

        _pointerDown = false;
        bool wasDrag = _scroller.PointerUp();
        int pressed = _pressedIndex;
        _pressedIndex = -1;
        _press.AnimateTo(0, 180);
        _driver.Start();

        if (wasDrag)
        {
            RestartBarHide();
            return;
        }

        int hit = HitTest(e.Location);
        if (hit >= 0 && hit == pressed)
        {
            SelectIndex(hit);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (HitTest(e.Location) >= 0)
        {
            ItemActivated?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHover(-1);
        if (_barHover)
        {
            _barHover = false;
            _barWidth.AnimateTo(3, 160);
            RestartBarHide();
        }

        _driver.Start();
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (e is HandledMouseEventArgs handled)
        {
            handled.Handled = true;
        }

        if (!HasOverflow)
        {
            return;
        }

        _scroller.ScrollBy(-e.Delta / 120.0 * Stride * 1.25, 240);
        ShowBar();
        RestartBarHide();
        _driver.Start();
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateScrollRange();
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

    // ───────────────────────── Çizim ─────────────────────────

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        ThemePalette p = _palette;
        g.Clear(p.Background);

        if (_items.Count == 0)
        {
            DrawEmptyState(g, p);
            return;
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        double scroll = _scroller.Offset;
        float width = ClientSize.Width - (Pad * 2);
        long entryElapsed = _entryRunning ? _entryClock.ElapsedMilliseconds : long.MaxValue;
        int firstVisible = (int)Math.Max(0, (scroll - Pad) / Stride);

        // 1) Seçim vurgusu (öğeden bağımsız kayar)
        if (_selectedIndex >= 0 && _selAlpha.Value > 0.01)
        {
            ItemState selected = _items[_selectedIndex];
            float y = (float)(ItemTop(_selectedIndex) + selected.Offset.Value + _selDelta.Value - scroll);
            var rect = new RectangleF(Pad, y, width, ItemHeight);
            Color fill = Gfx.Blend(p.Background, SelectedFill(p), _selAlpha.Value);
            Gfx.FillRounded(g, fill, rect, Sf(6));

            // Kayma sırasında hafifçe uzayan vurgu çubuğu (WinUI NavigationView benzeri).
            double progress = _selDeltaStart == 0 ? 1 : 1 - Math.Abs(_selDelta.Value / _selDeltaStart);
            double stretch = 4 * progress * (1 - progress);
            float pillH = Sf(20) * (float)(1 + (0.9 * stretch));
            var pill = new RectangleF(Pad + Sf(1), y + ((ItemHeight - pillH) / 2), Sf(3), pillH);
            Gfx.FillRounded(g, Gfx.Blend(fill, p.Accent, _selAlpha.Value), pill, Sf(1.5));
        }

        // 2) Kartlar
        for (int i = 0; i < _items.Count; i++)
        {
            ItemState state = _items[i];
            double alpha = state.Appear.Value;
            double entryDy = 0;
            if (_entryRunning)
            {
                int k = Math.Clamp(i - firstVisible, 0, EntryMaxStagger);
                double t = Math.Clamp((entryElapsed - (k * EntryStaggerMs)) / (double)EntryItemMs, 0, 1);
                double eased = Easing.OutCubic(t);
                entryDy = (1 - eased) * Sf(16);
                alpha = Math.Min(alpha, eased);
            }

            float y = (float)(ItemTop(i) + state.Offset.Value + entryDy - scroll);
            if (y > ClientSize.Height || y + ItemHeight < 0 || alpha <= 0.01)
            {
                continue;
            }

            double pressed = i == _pressedIndex ? _press.Value : 0;
            var rect = Gfx.Inset(new RectangleF(Pad, y, width, ItemHeight), (float)(pressed * Sf(1.5)));
            bool isSelected = i == _selectedIndex;

            double hoverAmount = isSelected ? 0 : state.Hover.Value * 0.05;
            double tint = (hoverAmount + (pressed * 0.04)) * alpha;
            if (tint > 0.002)
            {
                Gfx.FillRounded(g, Gfx.Blend(p.Background, p.Text, tint), rect, Sf(6));
            }

            DrawCard(g, p, state, rect, alpha, isSelected);
        }

        // 3) Kaydırma çubuğu
        if (HasOverflow && _barOpacity.Value > 0.01)
        {
            RectangleF thumb = ThumbRect();
            Color c = Color.FromArgb((int)(_barOpacity.Value * (_barHover || _barDragging ? 200 : 140)), p.TextMuted);
            Gfx.FillRounded(g, c, thumb, thumb.Width / 2);
        }

        // 4) Klavye odak halkası
        if (Focused && ShowFocusCues && _selectedIndex >= 0)
        {
            float y = (float)(ItemTop(_selectedIndex) + _items[_selectedIndex].Offset.Value + _selDelta.Value - scroll);
            Gfx.DrawRounded(g, p.Text, Gfx.Inset(new RectangleF(Pad, y, width, ItemHeight), Sf(1)), Sf(5), Sf(1.5));
        }
    }

    private void DrawCard(Graphics g, ThemePalette p, ItemState state, RectangleF rect, double alpha, bool selected)
    {
        Note note = state.Note;
        Color baseBg = selected ? SelectedFill(p) : p.Background;
        Color titleColor = Gfx.Blend(baseBg, p.Text, alpha);
        Color muted = Gfx.Blend(baseBg, p.TextMuted, alpha);
        const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                                      TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter;

        int x = (int)rect.X + S(14);
        int right = (int)rect.Right - S(10);
        int top = (int)rect.Y + S(8);
        int titleRight = right;

        if (note.IsPinned)
        {
            var pinRect = new Rectangle(right - S(16), top, S(16), S(22));
            FluentIcons.Draw(g, FluentIcons.Pin, _iconFont, pinRect, Gfx.Blend(baseBg, p.Pin, alpha));
            titleRight -= S(20);
        }

        TextRenderer.DrawText(g, note.Title, _titleFont, new Rectangle(x, top, titleRight - x, S(22)), titleColor, flags);

        string preview = state.Preview.Length > 0 ? state.Preview : "Boş not";
        TextRenderer.DrawText(g, preview, _previewFont, new Rectangle(x, top + S(22), right - x, S(19)), muted, flags);

        // Kategori çipi + zaman + etiketler
        int metaY = top + S(43);
        Size catSize = TextRenderer.MeasureText(g, note.Category, _metaFont, Size.Empty, TextFormatFlags.NoPadding);
        var chip = new RectangleF(x, metaY, catSize.Width + S(12), S(17));
        Color chipFill = Gfx.Blend(baseBg, p.Accent, 0.2 * alpha);
        Gfx.FillRounded(g, chipFill, chip, chip.Height / 2);
        TextRenderer.DrawText(g, note.Category, _metaFont, Rectangle.Round(chip), Gfx.Blend(baseBg, p.Accent, alpha),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

        string meta = RelativeTime(note.UpdatedAt);
        if (note.Tags.Count > 0)
        {
            meta += "   " + string.Join("  ", note.Tags.Take(3).Select(t => "#" + t));
        }

        int metaX = (int)chip.Right + S(8);
        TextRenderer.DrawText(g, meta, _metaFont, new Rectangle(metaX, metaY, right - metaX, S(17)), muted, flags);
    }

    private void DrawEmptyState(Graphics g, ThemePalette p)
    {
        int cy = ClientSize.Height / 3;
        FluentIcons.Draw(g, FluentIcons.Note, _emptyIconFont, new Rectangle(0, cy - S(40), ClientSize.Width, S(48)), p.TextMuted);
        TextRenderer.DrawText(g, _emptyText, _previewFont, new Rectangle(S(12), cy + S(12), ClientSize.Width - S(24), S(40)),
            p.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak);
    }

    // ───────────────────────── Animasyon ─────────────────────────

    private bool OnAnimationFrame()
    {
        _scroller.Step();
        _selDelta.Step();
        _selAlpha.Step();
        _press.Step();
        _barOpacity.Step();
        _barWidth.Step();

        bool itemsRunning = false;
        foreach (ItemState state in _items)
        {
            state.Hover.Step();
            state.Offset.Step();
            state.Appear.Step();
            itemsRunning |= state.Hover.IsRunning || state.Offset.IsRunning || state.Appear.IsRunning;
        }

        if (_entryRunning && _entryClock.ElapsedMilliseconds > EntryItemMs + (EntryStaggerMs * EntryMaxStagger))
        {
            _entryRunning = false;
        }

        return itemsRunning || _entryRunning || _scroller.IsAnimating || _selDelta.IsRunning || _selAlpha.IsRunning
               || _press.IsRunning || _barOpacity.IsRunning || _barWidth.IsRunning;
    }

    // ───────────────────────── Yardımcılar ─────────────────────────

    private float Sf(double logical) => (float)(logical * DeviceDpi / 96.0);

    private int S(double logical) => (int)Math.Round(Sf(logical));

    private int ItemTop(int index) => Pad + (index * Stride);

    private static Color SelectedFill(ThemePalette p) => Gfx.Blend(p.Background, p.Text, p.IsDark ? 0.085 : 0.06);

    private void UpdateScrollRange() => _scroller.Max = Math.Max(0, ContentHeight - ClientSize.Height);

    private bool IsOverBar(int x) => x >= ClientSize.Width - S(14);

    private int HitTest(Point point)
    {
        if (point.X < Pad || point.X > ClientSize.Width - Pad)
        {
            return -1;
        }

        double y = point.Y + _scroller.Offset - Pad;
        if (y < 0)
        {
            return -1;
        }

        int index = (int)(y / Stride);
        return index < _items.Count && y - (index * Stride) <= ItemHeight ? index : -1;
    }

    private RectangleF ThumbRect()
    {
        float track = ClientSize.Height - S(8);
        float thumbH = Math.Max(S(28), track * ClientSize.Height / Math.Max(1f, ContentHeight));
        double offset = Math.Clamp(_scroller.Offset, 0, _scroller.Max);
        float y = S(4) + (float)((track - thumbH) * (offset / Math.Max(1, _scroller.Max)));
        float w = Sf(_barWidth.Value);
        return new RectangleF(ClientSize.Width - Sf(3) - w, y, w, thumbH);
    }

    private void SetHover(int index)
    {
        if (index == _hoverIndex)
        {
            return;
        }

        if (_hoverIndex >= 0 && _hoverIndex < _items.Count)
        {
            _items[_hoverIndex].Hover.AnimateTo(0, 220);
        }

        _hoverIndex = index;
        if (index >= 0)
        {
            _items[index].Hover.AnimateTo(1, 110);
        }

        _driver.Start();
    }

    private void UpdateHoverFromCursor()
    {
        if (!IsHandleCreated || !Visible)
        {
            return;
        }

        Point local = PointToClient(Cursor.Position);
        if (ClientRectangle.Contains(local) && !IsOverBar(local.X))
        {
            SetHover(HitTest(local));
        }
    }

    private void ShowBar()
    {
        if (!HasOverflow)
        {
            return;
        }

        _barHideTimer.Stop();
        _barOpacity.AnimateTo(1, 120);
        _driver.Start();
    }

    private void RestartBarHide()
    {
        _barHideTimer.Stop();
        _barHideTimer.Start();
    }

    private static string RelativeTime(DateTime time)
    {
        TimeSpan diff = DateTime.Now - time;
        if (diff < TimeSpan.FromMinutes(1))
        {
            return "az önce";
        }

        if (diff < TimeSpan.FromHours(1))
        {
            return $"{(int)diff.TotalMinutes} dk önce";
        }

        if (time.Date == DateTime.Today)
        {
            return $"bugün {time:HH:mm}";
        }

        return time.Date == DateTime.Today.AddDays(-1) ? $"dün {time:HH:mm}" : time.ToString("dd MMM yyyy");
    }

    /// <summary>Her kartın animasyon durumu.</summary>
    private sealed class ItemState
    {
        private string _previewSource = string.Empty;

        public Note Note { get; set; } = null!;

        public Tween Hover { get; } = new();

        public Tween Offset { get; } = new();

        public Tween Appear { get; } = new(1);

        public string Preview { get; private set; } = string.Empty;

        /// <summary>İçeriğin ilk dolu satırından tek satırlık önizleme üretir (yalnızca içerik değiştiyse).</summary>
        public void RefreshPreview()
        {
            if (ReferenceEquals(_previewSource, Note.Content))
            {
                return;
            }

            _previewSource = Note.Content;
            Preview = BuildPreview(Note.Content);
        }

        private static string BuildPreview(string content)
        {
            foreach (string line in content.Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.Length == 0)
                {
                    continue;
                }

                var sb = new StringBuilder(Math.Min(trimmed.Length, 140));
                bool space = false;
                foreach (char c in trimmed)
                {
                    if (sb.Length >= 140)
                    {
                        break;
                    }

                    if (char.IsWhiteSpace(c))
                    {
                        if (!space)
                        {
                            sb.Append(' ');
                        }

                        space = true;
                    }
                    else
                    {
                        sb.Append(c);
                        space = false;
                    }
                }

                return sb.ToString();
            }

            return string.Empty;
        }
    }
}
