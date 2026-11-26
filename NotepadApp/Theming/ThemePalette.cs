namespace YMH219.NotepadApp.Theming;

/// <summary>
/// Uygulamanın renk paleti. Tüm renkler tek bir yerde tanımlanır (design tokens);
/// kontroller renkleri doğrudan değil, bu paletten alır.
/// </summary>
/// <param name="Name">Tema adı.</param>
/// <param name="IsDark">Koyu tema ise <c>true</c> (pencere başlık çubuğu için).</param>
/// <param name="Background">Pencere ve panel arka planı.</param>
/// <param name="Surface">Giriş alanları ve liste yüzeyi.</param>
/// <param name="SurfaceAlt">Menü/araç çubuğu yüzeyi.</param>
/// <param name="Border">Ayırıcı ve kenar çizgileri.</param>
/// <param name="Text">Birincil metin.</param>
/// <param name="TextMuted">İkincil (soluk) metin.</param>
/// <param name="Accent">Vurgu rengi.</param>
/// <param name="AccentSoft">Seçili öğe arka planı.</param>
/// <param name="Pin">Sabitlenmiş not işareti.</param>
/// <param name="Success">Başarılı kayıt göstergesi.</param>
/// <param name="Danger">Hata göstergesi.</param>
public sealed record ThemePalette(
    string Name,
    bool IsDark,
    Color Background,
    Color Surface,
    Color SurfaceAlt,
    Color Border,
    Color Text,
    Color TextMuted,
    Color Accent,
    Color AccentSoft,
    Color Pin,
    Color Success,
    Color Danger)
{
    /// <summary>Koyu tema (varsayılan).</summary>
    public static ThemePalette Dark { get; } = new(
        Name: "Koyu",
        IsDark: true,
        Background: Hex("#1B1C21"),
        Surface: Hex("#24262D"),
        SurfaceAlt: Hex("#2C2F38"),
        Border: Hex("#3A3D48"),
        Text: Hex("#E7E7EC"),
        TextMuted: Hex("#9497A3"),
        Accent: Hex("#8B6CFF"),
        AccentSoft: Hex("#363057"),
        Pin: Hex("#FFB547"),
        Success: Hex("#3DDC97"),
        Danger: Hex("#FF6B81"));

    /// <summary>Açık tema.</summary>
    public static ThemePalette Light { get; } = new(
        Name: "Açık",
        IsDark: false,
        Background: Hex("#F3F4F7"),
        Surface: Hex("#FFFFFF"),
        SurfaceAlt: Hex("#E9EBF0"),
        Border: Hex("#D4D7DF"),
        Text: Hex("#1E2230"),
        TextMuted: Hex("#6A6F7F"),
        Accent: Hex("#5B3DF5"),
        AccentSoft: Hex("#E6E0FF"),
        Pin: Hex("#D98200"),
        Success: Hex("#0F9D63"),
        Danger: Hex("#D3344F"));

    /// <summary>
    /// Paleti Windows'un vurgu rengiyle (Ayarlar › Kişiselleştirme › Renkler) yeniden üretir.
    /// Windows 11 Not Defteri de vurgu rengini sistemden alır.
    /// </summary>
    public ThemePalette WithAccent(Color accent) => this with
    {
        Accent = accent,
        AccentSoft = Gfx.Blend(Background, accent, IsDark ? 0.30 : 0.16),
    };

    private static Color Hex(string html) => ColorTranslator.FromHtml(html);
}
