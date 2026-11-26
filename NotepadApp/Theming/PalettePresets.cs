namespace YMH219.NotepadApp.Theming;

/// <summary>Hazır vurgu rengi: açık ve koyu tema için ayrı tonlar (okunabilirlik için).</summary>
/// <param name="Key">Ayarlarda saklanan anahtar.</param>
/// <param name="Name">Görünen ad.</param>
/// <param name="ForLight">Açık temadaki ton (daha koyu).</param>
/// <param name="ForDark">Koyu temadaki ton (daha açık).</param>
public sealed record AccentPreset(string Key, string Name, Color ForLight, Color ForDark);

/// <summary>Hazır zemin tonu: arka plan, yüzey ve metin renklerini birlikte belirler.</summary>
/// <param name="Key">Ayarlarda saklanan anahtar.</param>
/// <param name="Name">Görünen ad.</param>
/// <param name="Light">Açık tema paleti.</param>
/// <param name="Dark">Koyu tema paleti.</param>
public sealed record TonePreset(string Key, string Name, ThemePalette Light, ThemePalette Dark);

/// <summary>
/// Kullanıcının seçebileceği renk paletleri. Son palet üç seçimin birleşimidir:
/// tema modu (açık/koyu) × zemin tonu × vurgu rengi.
/// </summary>
public static class PalettePresets
{
    /// <summary>Windows vurgu rengini kullanan seçenek.</summary>
    public const string SystemAccentKey = "system";

    /// <summary>Varsayılan zemin tonu.</summary>
    public const string DefaultToneKey = "default";

    /// <summary>Hazır vurgu renkleri.</summary>
    public static IReadOnlyList<AccentPreset> Accents { get; } = new[]
    {
        new AccentPreset("lavender", "Lavanta", Hex("#5B3DF5"), Hex("#A890FF")),
        new AccentPreset("ocean", "Okyanus", Hex("#0067C0"), Hex("#4CC2FF")),
        new AccentPreset("teal", "Turkuaz", Hex("#00786F"), Hex("#3DD6C8")),
        new AccentPreset("emerald", "Zümrüt", Hex("#107C41"), Hex("#5ED38F")),
        new AccentPreset("sunset", "Gün batımı", Hex("#C04B00"), Hex("#FF9E5E")),
        new AccentPreset("rose", "Gül", Hex("#C2185B"), Hex("#FF80B5")),
        new AccentPreset("graphite", "Grafit", Hex("#4A5262"), Hex("#B9C0CE")),
    };

    /// <summary>Hazır zemin tonları.</summary>
    public static IReadOnlyList<TonePreset> Tones { get; } = new[]
    {
        new TonePreset(DefaultToneKey, "Varsayılan", ThemePalette.Light, ThemePalette.Dark),
        new TonePreset("paper", "Kağıt",
            ThemePalette.Light with
            {
                Name = "Kağıt", Background = Hex("#F2ECE1"), Surface = Hex("#FBF7F0"), SurfaceAlt = Hex("#E9E1D2"),
                Border = Hex("#DACFBC"), Text = Hex("#3A3024"), TextMuted = Hex("#7B6E5C"),
            },
            ThemePalette.Dark with
            {
                Name = "Kağıt", Background = Hex("#1C1915"), Surface = Hex("#26221D"), SurfaceAlt = Hex("#2F2A24"),
                Border = Hex("#433B32"), Text = Hex("#EEE6D7"), TextMuted = Hex("#A79B89"),
            }),
        new TonePreset("night", "Gece mavisi",
            ThemePalette.Light with
            {
                Name = "Gece mavisi", Background = Hex("#ECF0F7"), Surface = Hex("#FFFFFF"), SurfaceAlt = Hex("#DFE6F0"),
                Border = Hex("#CAD4E2"), Text = Hex("#18212F"), TextMuted = Hex("#5D6A7F"),
            },
            ThemePalette.Dark with
            {
                Name = "Gece mavisi", Background = Hex("#0D1420"), Surface = Hex("#152030"), SurfaceAlt = Hex("#1B2839"),
                Border = Hex("#2A3A50"), Text = Hex("#E2E9F4"), TextMuted = Hex("#8C99AF"),
            }),
        new TonePreset("ink", "Mürekkep",
            ThemePalette.Light with
            {
                Name = "Mürekkep", Background = Hex("#FFFFFF"), Surface = Hex("#F6F6F7"), SurfaceAlt = Hex("#EEEEF0"),
                Border = Hex("#DDDDE1"), Text = Hex("#111114"), TextMuted = Hex("#66666E"),
            },
            ThemePalette.Dark with
            {
                Name = "Mürekkep", Background = Hex("#000000"), Surface = Hex("#0F0F11"), SurfaceAlt = Hex("#18181B"),
                Border = Hex("#2A2A2F"), Text = Hex("#EDEDF0"), TextMuted = Hex("#8E8E97"),
            }),
    };

    /// <summary>Üç seçimi birleştirerek son paleti üretir. Bilinmeyen anahtarlar varsayılana düşer.</summary>
    public static ThemePalette Resolve(bool dark, string? toneKey, string? accentKey)
    {
        TonePreset tone = Tones.FirstOrDefault(t => t.Key == toneKey) ?? Tones[0];
        ThemePalette palette = dark ? tone.Dark : tone.Light;
        Color? accent = AccentColor(dark, accentKey);
        return accent is Color c ? palette.WithAccent(c) : palette;
    }

    /// <summary>Seçilen vurgu renginin temaya uygun tonu; Windows rengi okunamazsa <c>null</c>.</summary>
    public static Color? AccentColor(bool dark, string? accentKey)
    {
        AccentPreset? preset = Accents.FirstOrDefault(a => a.Key == accentKey);
        if (preset is not null)
        {
            return dark ? preset.ForDark : preset.ForLight;
        }

        return SystemTheme.GetAccentColor(dark);
    }

    private static Color Hex(string html) => ColorTranslator.FromHtml(html);
}
