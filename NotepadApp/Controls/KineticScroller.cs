using System.Diagnostics;
using YMH219.NotepadApp.Theming;

namespace YMH219.NotepadApp.Controls;

/// <summary>
/// Dokunmatik ekran ve fare sürüklemesi için momentumlu (kinetik) kaydırma motoru.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Parmak/fare sürüklenince içerik parmağı birebir takip eder.</item>
/// <item>Sınır aşılırsa lastik bant (rubber-band) direnci uygulanır, bırakınca geri yaylanır.</item>
/// <item>Hızlı bırakılırsa son hıza göre yavaşlayarak kaymaya devam eder (atalet).</item>
/// <item>Fare tekerleği ve hassas dokunmatik yüzey küçük adımlarla yumuşak kaydırır.</item>
/// </list>
/// Eksenden bağımsızdır: dikey listede Y, yatay çip çubuğunda X koordinatı verilir.
/// </remarks>
internal sealed class KineticScroller
{
    private const double RubberBandFactor = 0.35;
    private const double MomentumMs = 260;

    private readonly Tween _offset = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _max;
    private bool _candidate;
    private double _startPos;
    private double _startOffset;
    private double _lastPos;
    private double _lastTime;
    private double _velocity;

    /// <summary>Anlık kaydırma miktarı (piksel). Lastik bant sırasında sınır dışında olabilir.</summary>
    public double Offset => _offset.Value;

    /// <summary>Animasyonun hedeflediği kaydırma miktarı.</summary>
    public double Target => _offset.Target;

    /// <summary>Kullanıcı şu anda sürüklüyor mu?</summary>
    public bool IsDragging { get; private set; }

    /// <summary>Kaydırma animasyonu sürüyor mu?</summary>
    public bool IsAnimating => _offset.IsRunning;

    /// <summary>Kaydırılabilecek en büyük değer.</summary>
    public double Max
    {
        get => _max;
        set
        {
            _max = Math.Max(0, value);
            if (!IsDragging && (_offset.Target > _max || _offset.Value > _max))
            {
                _offset.Snap(Math.Min(_offset.Value, _max));
            }
        }
    }

    /// <summary>Bir animasyon karesi ilerletir.</summary>
    public bool Step() => _offset.Step();

    /// <summary>Hedefe göreli kaydırır (tekerlek için; art arda gelen adımlar birikir).</summary>
    public void ScrollBy(double delta, double durationMs = 220) => ScrollTo(_offset.Target + delta, durationMs);

    /// <summary>Belirli bir konuma yumuşakça kaydırır.</summary>
    public void ScrollTo(double value, double durationMs = 220) =>
        _offset.AnimateTo(Math.Clamp(value, 0, _max), durationMs, Easing.OutCubic);

    /// <summary>Animasyonsuz konumlandırır.</summary>
    public void Snap(double value) => _offset.Snap(Math.Clamp(value, 0, _max));

    /// <summary>İşaretçi (parmak/fare) basıldı.</summary>
    public void PointerDown(double position)
    {
        _candidate = true;
        IsDragging = false;
        _startPos = _lastPos = position;
        _startOffset = _offset.Value;
        _lastTime = _clock.Elapsed.TotalMilliseconds;
        _velocity = 0;
        _offset.Snap(_offset.Value); // Süren momentumu parmakla durdur.
    }

    /// <summary>İşaretçi hareket etti.</summary>
    /// <param name="position">Yeni konum.</param>
    /// <param name="threshold">Tıklamayı sürüklemeden ayıran eşik (piksel).</param>
    /// <returns>Sürükleme modundaysa <c>true</c> (tıklama iptal edilmelidir).</returns>
    public bool PointerMove(double position, double threshold)
    {
        if (!_candidate)
        {
            return false;
        }

        if (!IsDragging && Math.Abs(position - _startPos) < threshold)
        {
            return false;
        }

        IsDragging = true;
        double now = _clock.Elapsed.TotalMilliseconds;
        double dt = now - _lastTime;
        if (dt > 0)
        {
            double instant = (position - _lastPos) / dt;
            _velocity = (_velocity * 0.25) + (instant * 0.75); // Basit alçak geçiren filtre.
        }

        _lastPos = position;
        _lastTime = now;
        _offset.Snap(ApplyRubberBand(_startOffset - (position - _startPos)));
        return true;
    }

    /// <summary>İşaretçi bırakıldı.</summary>
    /// <returns>Bir sürükleme tamamlandıysa <c>true</c>.</returns>
    public bool PointerUp()
    {
        bool wasDragging = IsDragging;
        _candidate = false;
        IsDragging = false;
        if (!wasDragging)
        {
            return false;
        }

        // Parmak bırakmadan önce durduysa momentum verme.
        if (_clock.Elapsed.TotalMilliseconds - _lastTime > 90)
        {
            _velocity = 0;
        }

        double projected = _offset.Value - (_velocity * MomentumMs);
        double duration = Math.Clamp(Math.Abs(_velocity) * 700, 280, 900);
        _offset.AnimateTo(Math.Clamp(projected, 0, _max), duration, Easing.OutQuint);
        return true;
    }

    private double ApplyRubberBand(double raw)
    {
        if (raw < 0)
        {
            return raw * RubberBandFactor;
        }

        return raw > _max ? _max + ((raw - _max) * RubberBandFactor) : raw;
    }
}
