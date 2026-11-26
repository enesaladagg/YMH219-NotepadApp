using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using YMH219.NotepadApp.Theming;

namespace YMH219.NotepadApp.Controls;

/// <summary>
/// Sayfa geçişi animasyonları için hedef kontrolün üzerine geçici olarak yerleşen katman.
/// </summary>
/// <remarks>
/// WinForms kontrolleri saydamlık (opacity) desteklemediği için şu teknik kullanılır:
/// yeni içeriğin bir görüntüsü alınır (DrawToBitmap), katman bu görüntüyü kaydırarak ve
/// arka plan renginden belirginleştirerek çizer, animasyon bitince kaybolur.
/// Katman fare tıklamalarını geçirir (HTTRANSPARENT); kullanıcı animasyonu beklemek zorunda kalmaz.
/// </remarks>
public sealed class TransitionOverlay : Control
{
    private const int WmNcHitTest = 0x0084;
    private const int HtTransparent = -1;

    private readonly Tween _progress = new(1);
    private readonly AnimationDriver _driver;
    private Bitmap? _after;
    private Bitmap? _before;
    private Color _veil;
    private int _direction;

    /// <summary>Yeni bir geçiş katmanı oluşturur.</summary>
    public TransitionOverlay()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        Visible = false;
        _driver = new AnimationDriver(this, OnAnimationFrame);
    }

    /// <summary>Bir kontrolün o anki görüntüsünü alır.</summary>
    /// <returns>Görüntü; alınamazsa <c>null</c>.</returns>
    public static Bitmap? Snapshot(Control target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!AnimationClock.Enabled || !target.Visible || target.Width <= 0 || target.Height <= 0)
        {
            return null;
        }

        try
        {
            var bitmap = new Bitmap(target.Width, target.Height, PixelFormat.Format32bppPArgb);
            target.DrawToBitmap(bitmap, new Rectangle(Point.Empty, target.Size));
            return bitmap;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or ExternalException)
        {
            return null;
        }
    }

    /// <summary>
    /// Giriş geçişi: hedefin yeni içeriği <paramref name="direction"/> yönünden kayarak belirir.
    /// </summary>
    /// <param name="target">Animasyonlu gösterilecek kontrol (katmanla aynı ebeveynde).</param>
    /// <param name="veil">Başlangıçtaki arka plan rengi.</param>
    /// <param name="direction">+1: aşağıdan yukarı, -1: yukarıdan aşağı, 0: hafif aşağıdan.</param>
    public void PlayEntrance(Control target, Color veil, int direction)
    {
        target.PerformLayout();
        Bitmap? after = Snapshot(target);
        if (after is null)
        {
            return;
        }

        Start(target, after, null, veil, direction == 0 ? 1 : Math.Sign(direction), 270);
    }

    /// <summary>Çapraz geçiş: <paramref name="before"/> görüntüsü hedefin yeni haline yumuşakça dönüşür (tema değişimi).</summary>
    public void PlayCrossfade(Control target, Bitmap before)
    {
        ArgumentNullException.ThrowIfNull(before);
        Bitmap? after = Snapshot(target);
        if (after is null)
        {
            before.Dispose();
            return;
        }

        Start(target, after, before, Color.Transparent, 0, 320);
    }

    /// <inheritdoc />
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmNcHitTest)
        {
            m.Result = (IntPtr)HtTransparent;
            return;
        }

        base.WndProc(ref m);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _driver.Dispose();
            ReleaseBitmaps();
        }

        base.Dispose(disposing);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        double t = _progress.Value;

        if (_before is not null && _after is not null)
        {
            g.DrawImageUnscaled(_after, 0, 0);
            DrawWithAlpha(g, _before, 0, (float)(1 - t));
            return;
        }

        g.Clear(_veil);
        if (_after is null)
        {
            return;
        }

        int dy = (int)Math.Round((1 - t) * 18 * (DeviceDpi / 96.0) * _direction);
        g.DrawImageUnscaled(_after, 0, dy);
        int alpha = (int)(255 * (1 - t));
        if (alpha > 0)
        {
            using var veil = new SolidBrush(Color.FromArgb(alpha, _veil));
            g.FillRectangle(veil, ClientRectangle);
        }
    }

    private void Start(Control target, Bitmap after, Bitmap? before, Color veil, int direction, double durationMs)
    {
        ReleaseBitmaps();
        _after = after;
        _before = before;
        _veil = veil;
        _direction = direction;

        Rectangle bounds = target.Bounds;
        if (target.Parent != Parent && target.Parent is not null && Parent is not null)
        {
            bounds = Parent.RectangleToClient(target.Parent.RectangleToScreen(bounds));
        }

        Bounds = bounds;
        Visible = true;
        BringToFront();
        _progress.Snap(0);
        _progress.AnimateTo(1, durationMs, Easing.OutCubic);
        Refresh();
        _driver.Start();
    }

    private bool OnAnimationFrame()
    {
        _progress.Step();
        if (_progress.IsRunning)
        {
            return true;
        }

        Visible = false;
        ReleaseBitmaps();
        return false;
    }

    private void ReleaseBitmaps()
    {
        _after?.Dispose();
        _before?.Dispose();
        _after = _before = null;
    }

    private static void DrawWithAlpha(Graphics g, Image image, int y, float alpha)
    {
        if (alpha <= 0.01f)
        {
            return;
        }

        using var attributes = new ImageAttributes();
        attributes.SetColorMatrix(new ColorMatrix { Matrix33 = alpha });
        g.DrawImage(image, new Rectangle(0, y, image.Width, image.Height),
            0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
    }
}
