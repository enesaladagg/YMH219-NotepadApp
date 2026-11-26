using System.Diagnostics;
using System.Runtime.InteropServices;

namespace YMH219.NotepadApp.Theming;

/// <summary>Yumuşatma (easing) fonksiyonları. Girdi ve çıktı [0, 1] aralığındadır.</summary>
public static class Easing
{
    /// <summary>Hızlı başlayıp yavaşlayarak duran eğri (Fluent "decelerate").</summary>
    public static double OutCubic(double t) => 1 - Math.Pow(1 - t, 3);

    /// <summary>Daha belirgin yavaşlayan eğri; kayma ve momentum için.</summary>
    public static double OutQuint(double t) => 1 - Math.Pow(1 - t, 5);
}

/// <summary>
/// Tüm animasyonları tek bir zamanlayıcıdan (~60 FPS) besleyen ortak saat.
/// </summary>
/// <remarks>
/// Her kontrolün kendi Timer'ını açması yerine tek saat kullanılır; hiçbir animasyon
/// çalışmıyorken saat tamamen durur (boşta CPU kullanımı sıfır).
/// Windows'ta "Animasyon efektleri" kapalıysa tüm geçişler anında tamamlanır (erişilebilirlik).
/// </remarks>
public static class AnimationClock
{
    private const uint SpiGetClientAreaAnimation = 0x1042;

    private static System.Windows.Forms.Timer? _timer;
    private static EventHandler? _tick;
    private static bool _userEnabled = true;

    /// <summary>Animasyonlar hem kullanıcı ayarında hem Windows'ta açıksa <c>true</c>.</summary>
    public static bool Enabled => _userEnabled && SystemAnimationsEnabled();

    /// <summary>Uygulama içi "Animasyonlar" tercihini ayarlar.</summary>
    public static void SetUserPreference(bool enabled) => _userEnabled = enabled;

    internal static void Subscribe(EventHandler handler)
    {
        _tick += handler;
        _timer ??= CreateTimer();
        if (!_timer.Enabled)
        {
            _timer.Start();
        }
    }

    internal static void Unsubscribe(EventHandler handler)
    {
        _tick -= handler;
        if (_tick is null)
        {
            _timer?.Stop();
        }
    }

    private static System.Windows.Forms.Timer CreateTimer()
    {
        var timer = new System.Windows.Forms.Timer { Interval = 15 };
        timer.Tick += (_, _) => _tick?.Invoke(null, EventArgs.Empty);
        return timer;
    }

    private static bool SystemAnimationsEnabled()
    {
        try
        {
            return !SystemParametersInfo(SpiGetClientAreaAnimation, 0, out bool enabled, 0) || enabled;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return true;
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint param,
        [MarshalAs(UnmanagedType.Bool)] out bool value, uint winIni);
}

/// <summary>
/// Bir sayısal değeri zaman içinde hedefe doğru yumuşakça taşıyan ara değer (tween).
/// </summary>
/// <remarks>
/// Zamana dayalıdır (Stopwatch), kare sayısına değil; sistem yavaşlasa bile animasyon
/// süresi değişmez, yalnızca kare atlanır.
/// </remarks>
public sealed class Tween
{
    private readonly Stopwatch _clock = new();
    private double _from;
    private double _to;
    private double _durationMs = 1;
    private Func<double, double> _easing = Easing.OutCubic;

    /// <summary>Başlangıç değeriyle yeni bir tween oluşturur.</summary>
    public Tween(double initial = 0)
    {
        Value = _from = _to = initial;
    }

    /// <summary>Anlık değer.</summary>
    public double Value { get; private set; }

    /// <summary>Hedef değer.</summary>
    public double Target => _to;

    /// <summary>Animasyon sürüyorsa <c>true</c>.</summary>
    public bool IsRunning { get; private set; }

    /// <summary>Mevcut değerden hedefe animasyon başlatır.</summary>
    /// <param name="target">Hedef değer.</param>
    /// <param name="durationMs">Süre (ms).</param>
    /// <param name="easing">Yumuşatma fonksiyonu (varsayılan <see cref="Easing.OutCubic"/>).</param>
    public void AnimateTo(double target, double durationMs, Func<double, double>? easing = null)
    {
        if (!AnimationClock.Enabled || durationMs <= 0)
        {
            Snap(target);
            return;
        }

        if (IsRunning ? target.Equals(_to) : target.Equals(Value))
        {
            return;
        }

        _from = Value;
        _to = target;
        _durationMs = durationMs;
        _easing = easing ?? Easing.OutCubic;
        _clock.Restart();
        IsRunning = true;
    }

    /// <summary>Değeri animasyonsuz olarak hemen ayarlar.</summary>
    public void Snap(double value)
    {
        Value = _from = _to = value;
        IsRunning = false;
        _clock.Reset();
    }

    /// <summary>Bir kare ilerletir.</summary>
    /// <returns>Bu karede değer değiştiyse <c>true</c>.</returns>
    public bool Step()
    {
        if (!IsRunning)
        {
            return false;
        }

        double t = Math.Clamp(_clock.Elapsed.TotalMilliseconds / _durationMs, 0, 1);
        Value = _from + ((_to - _from) * _easing(t));
        if (t >= 1)
        {
            Value = _to;
            IsRunning = false;
        }

        return true;
    }
}

/// <summary>
/// Bir kontrolü <see cref="AnimationClock"/>'a bağlayan yardımcı (composition).
/// Animasyon bitince kendiliğinden saatten ayrılır.
/// </summary>
public sealed class AnimationDriver : IDisposable
{
    private readonly Control _owner;
    private readonly Func<bool> _frame;
    private bool _ticking;

    /// <summary>Yeni sürücü oluşturur.</summary>
    /// <param name="owner">Her karede yeniden çizilecek kontrol.</param>
    /// <param name="frame">Kare fonksiyonu; animasyon sürüyorsa <c>true</c> döndürmelidir.</param>
    public AnimationDriver(Control owner, Func<bool> frame)
    {
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        _frame = frame ?? throw new ArgumentNullException(nameof(frame));
    }

    /// <summary>Kare akışını başlatır (zaten çalışıyorsa bir şey yapmaz).</summary>
    public void Start()
    {
        if (_ticking || _owner.IsDisposed)
        {
            return;
        }

        _ticking = true;
        AnimationClock.Subscribe(OnTick);
    }

    /// <inheritdoc />
    public void Dispose() => Stop();

    private void Stop()
    {
        if (!_ticking)
        {
            return;
        }

        _ticking = false;
        AnimationClock.Unsubscribe(OnTick);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_owner.IsDisposed)
        {
            Stop();
            return;
        }

        bool running = _frame();
        _owner.Invalidate();
        if (!running)
        {
            Stop();
        }
    }
}
