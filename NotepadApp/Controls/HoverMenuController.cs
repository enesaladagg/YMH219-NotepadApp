using System.Diagnostics;
using System.Runtime.CompilerServices;
using YMH219.NotepadApp.Theming;

namespace YMH219.NotepadApp.Controls;

/// <summary>
/// Menü çubuğundaki "Dosya", "Düzen" gibi başlıkların tıklamadan, üzerine gelince açılmasını sağlar.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><b>Niyet gecikmesi:</b> Fare bir başlıkta ~140 ms durursa menü açılır; üzerinden geçip gitmek açmaz.</item>
/// <item><b>Gezinme:</b> Bir menü açıkken başka başlığa geçilince o menü hemen açılır; alt menüler de üzerine gelince açılır.</item>
/// <item><b>Bağışlayıcı kapanma:</b> Fare menüden çıkınca ~400 ms beklenir; yanlışlıkla taşan fare menüyü kapatmaz.</item>
/// <item>Fareyle açılmış bir menüye tıklamak onu kapatmaz, "sabitler"; dışarı tıklayınca kapanır.</item>
/// </list>
/// Fare konumu kısa aralıklarla yoklanır (yalnızca menü çubuğu veya bir menü kullanımdayken).
/// </remarks>
public sealed class HoverMenuController : IDisposable
{
    private readonly MenuStrip _menu;
    private readonly Func<bool> _canOpen;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 30 };
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private ToolStripMenuItem? _candidate;
    private long _candidateSince;
    private long _outsideSince = -1;
    /// <summary>Menüler fareyle (tıklamadan) açıldıysa <c>true</c>; başlıklar arası geçişte de sürer.</summary>
    private bool _hoverSession;
    private ToolStripMenuItem? _keepOpen;

    /// <summary>Denetleyiciyi menü çubuğuna bağlar.</summary>
    /// <param name="menu">Menü çubuğu.</param>
    /// <param name="canOpen">Menünün açılabileceği durumu bildiren koşul (ör. pencere etkin mi?).</param>
    public HoverMenuController(MenuStrip menu, Func<bool> canOpen)
    {
        _menu = menu ?? throw new ArgumentNullException(nameof(menu));
        _canOpen = canOpen ?? throw new ArgumentNullException(nameof(canOpen));
        _menu.MouseEnter += (_, _) => _timer.Start();
        _menu.MouseMove += (_, _) => _timer.Start();
        _timer.Tick += OnTick;

        foreach (ToolStripMenuItem item in TopLevelItems())
        {
            ToolStripMenuItem captured = item;
            item.MouseDown += (_, _) =>
            {
                // Hover ile açılmış menüye tıklanırsa kapanmasın; tıklanmış (kalıcı) menüye dönüşsün.
                if (_hoverSession && captured.DropDown.Visible)
                {
                    _keepOpen = captured;
                    _hoverSession = false;
                }
            };
            item.DropDown.Closing += (_, e) =>
            {
                if (_keepOpen == captured && e.CloseReason != ToolStripDropDownCloseReason.AppFocusChange)
                {
                    e.Cancel = true;
                }

                _keepOpen = null;
            };

            DropDownAnimator.Attach(item.DropDown);
        }
    }

    /// <summary>Menünün açılması için gereken bekleme (ms).</summary>
    public int OpenDelayMs { get; set; } = 140;

    /// <summary>Fare menüden çıktıktan sonra kapanma beklemesi (ms).</summary>
    public int CloseDelayMs { get; set; } = 420;

    /// <inheritdoc />
    public void Dispose()
    {
        _timer.Stop();
        _timer.Dispose();
    }

    private IEnumerable<ToolStripMenuItem> TopLevelItems() =>
        _menu.Items.OfType<ToolStripMenuItem>().Where(i => i.HasDropDownItems);

    private void OnTick(object? sender, EventArgs e)
    {
        long now = _clock.ElapsedMilliseconds;
        Point cursor = Cursor.Position;
        ToolStripMenuItem? open = TopLevelItems().FirstOrDefault(i => i.DropDown.Visible);
        ToolStripMenuItem? hovered = TopLevelItems().FirstOrDefault(i =>
            i.Visible && i.Enabled && _menu.RectangleToScreen(i.Bounds).Contains(cursor));

        if (hovered is not null)
        {
            _outsideSince = -1;
            if (open == hovered)
            {
                _candidate = null;
                return;
            }

            if (_candidate != hovered)
            {
                _candidate = hovered;
                _candidateSince = now;
            }

            int delay = open is not null ? 70 : OpenDelayMs;
            if (now - _candidateSince >= delay && (open is not null || _canOpen()))
            {
                if (open is null)
                {
                    _hoverSession = true; // Yeni oturum fareyle başladı.
                }

                open?.HideDropDown();
                hovered.ShowDropDown();
                _candidate = null;
            }

            return;
        }

        _candidate = null;
        if (open is null)
        {
            _hoverSession = false;
            if (!_menu.RectangleToScreen(_menu.ClientRectangle).Contains(cursor))
            {
                _timer.Stop();
            }

            return;
        }

        if (IsOverDropDownTree(open.DropDown, cursor) || !_hoverSession)
        {
            _outsideSince = -1;
            return;
        }

        if (_outsideSince < 0)
        {
            _outsideSince = now;
        }
        else if (now - _outsideSince >= CloseDelayMs)
        {
            open.HideDropDown();
            _hoverSession = false;
            _outsideSince = -1;
        }
    }

    private static bool IsOverDropDownTree(ToolStripDropDown dropDown, Point screenPoint)
    {
        if (!dropDown.Visible)
        {
            return false;
        }

        if (dropDown.Bounds.Contains(screenPoint))
        {
            return true;
        }

        foreach (ToolStripItem item in dropDown.Items)
        {
            if (item is ToolStripMenuItem { HasDropDownItems: true } child && IsOverDropDownTree(child.DropDown, screenPoint))
            {
                return true;
            }
        }

        return false;
    }
}

/// <summary>Açılır menülere Windows 11 tarzı yumuşak belirme (fade-in) animasyonu ekler.</summary>
public static class DropDownAnimator
{
    private static readonly ConditionalWeakTable<ToolStripDropDown, FadeState> States = new();

    /// <summary>Menüyü ve tüm alt menülerini animasyona bağlar (birden çok çağrı güvenlidir).</summary>
    public static void Attach(ToolStripDropDown dropDown)
    {
        ArgumentNullException.ThrowIfNull(dropDown);
        if (States.TryGetValue(dropDown, out _))
        {
            return;
        }

        var state = new FadeState(dropDown);
        States.Add(dropDown, state);
        dropDown.Opening += (_, _) =>
        {
            if (AnimationClock.Enabled)
            {
                dropDown.Opacity = 0.01;
            }
        };
        dropDown.Opened += (_, _) => state.Play();

        foreach (ToolStripItem item in dropDown.Items)
        {
            if (item is ToolStripMenuItem { HasDropDownItems: true } child)
            {
                Attach(child.DropDown);
            }
        }
    }

    private sealed class FadeState
    {
        private readonly ToolStripDropDown _dropDown;
        private readonly Tween _opacity = new(1);
        private readonly AnimationDriver _driver;

        public FadeState(ToolStripDropDown dropDown)
        {
            _dropDown = dropDown;
            _driver = new AnimationDriver(dropDown, Frame);
        }

        public void Play()
        {
            _opacity.Snap(0.01);
            _opacity.AnimateTo(1, 140, Easing.OutCubic);
            if (!_opacity.IsRunning)
            {
                _dropDown.Opacity = 1;
                return;
            }

            _driver.Start();
        }

        private bool Frame()
        {
            _opacity.Step();
            _dropDown.Opacity = _opacity.IsRunning ? Math.Max(0.01, _opacity.Value) : 1;
            return _opacity.IsRunning;
        }
    }
}
