namespace YMH219.NotepadApp.Models;

/// <summary>Tema seçimi.</summary>
public enum ThemeMode
{
    /// <summary>Windows ayarını takip et (Not Defteri'nin varsayılanı).</summary>
    System,

    /// <summary>Her zaman açık tema.</summary>
    Light,

    /// <summary>Her zaman koyu tema.</summary>
    Dark,
}

/// <summary>
/// Kullanıcının görünüm tercihleri. <c>settings.json</c> dosyasında saklanır; böylece
/// uygulama Windows Not Defteri gibi pencere boyutunu, temayı ve yakınlaştırmayı hatırlar.
/// </summary>
public sealed class AppSettings
{
    /// <summary>En düşük yakınlaştırma yüzdesi.</summary>
    public const int MinZoom = 50;

    /// <summary>En yüksek yakınlaştırma yüzdesi.</summary>
    public const int MaxZoom = 300;

    /// <summary>Tema tercihi.</summary>
    public ThemeMode Theme { get; set; } = ThemeMode.System;

    /// <summary>Vurgu rengi anahtarı ("system" = Windows vurgu rengi).</summary>
    public string AccentKey { get; set; } = "system";

    /// <summary>Zemin tonu anahtarı ("default", "paper", "night", "ink").</summary>
    public string ToneKey { get; set; } = "default";

    /// <summary>Yazım denetimi açık mı?</summary>
    public bool SpellCheck { get; set; } = true;

    /// <summary>Yazım denetimi dili (BCP-47 etiketi).</summary>
    public string SpellLanguage { get; set; } = "tr-TR";

    /// <summary>Sözcük kaydırma.</summary>
    public bool WordWrap { get; set; } = true;

    /// <summary>Durum çubuğu görünür mü?</summary>
    public bool ShowStatusBar { get; set; } = true;

    /// <summary>Editör yakınlaştırma yüzdesi.</summary>
    public int ZoomPercent { get; set; } = 100;

    /// <summary>Uygulama içi animasyonlar açık mı? (Windows ayarı kapalıysa yine de kapalıdır.)</summary>
    public bool Animations { get; set; } = true;

    /// <summary>Kenar çubuğu genişliği (piksel).</summary>
    public int SplitterDistance { get; set; } = 330;

    /// <summary>Pencere sol konumu.</summary>
    public int WindowX { get; set; }

    /// <summary>Pencere üst konumu.</summary>
    public int WindowY { get; set; }

    /// <summary>Pencere genişliği (0: kayıtlı değil).</summary>
    public int WindowWidth { get; set; }

    /// <summary>Pencere yüksekliği (0: kayıtlı değil).</summary>
    public int WindowHeight { get; set; }

    /// <summary>Pencere ekranı kaplıyor muydu?</summary>
    public bool WindowMaximized { get; set; }

    /// <summary>Elle düzenlenmiş/bozuk değerleri güvenli aralığa çeker.</summary>
    public void Normalize()
    {
        ZoomPercent = Math.Clamp(ZoomPercent, MinZoom, MaxZoom);
        SplitterDistance = Math.Clamp(SplitterDistance, 200, 800);
        if (!Enum.IsDefined(Theme))
        {
            Theme = ThemeMode.System;
        }

        AccentKey = string.IsNullOrWhiteSpace(AccentKey) ? "system" : AccentKey;
        ToneKey = string.IsNullOrWhiteSpace(ToneKey) ? "default" : ToneKey;
        SpellLanguage = string.IsNullOrWhiteSpace(SpellLanguage) ? "tr-TR" : SpellLanguage;
    }
}
