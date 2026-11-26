using YMH219.NotepadApp.Interfaces;
using YMH219.NotepadApp.Models;
using YMH219.NotepadApp.Theming;

namespace YMH219.NotepadApp.Controls;

/// <summary>
/// Araç çubuğundaki tema düğmesinden açılan "Kişiselleştir" paneli:
/// tema modu, vurgu rengi ve zemin tonu tek yerden, canlı önizlemeyle seçilir.
/// </summary>
/// <remarks>
/// Kompozisyon örneği: panel kendi çizim kodu yazmak yerine mevcut <see cref="ChipBar"/> ve
/// <see cref="SwatchPicker"/> kontrollerini bir araya getirir.
/// </remarks>
public sealed class ThemeFlyout : Panel, IThemeable
{
    private static readonly string[] ModeNames = { "Sistem", "Açık", "Koyu" };

    private readonly Label _header = new() { Text = "Kişiselleştir", AutoSize = false };
    private readonly Label _modeLabel = new() { Text = "Tema", AutoSize = false, Tag = "muted" };
    private readonly Label _accentLabel = new() { Text = "Vurgu rengi", AutoSize = false, Tag = "muted" };
    private readonly Label _toneLabel = new() { Text = "Zemin tonu", AutoSize = false, Tag = "muted" };
    private readonly ChipBar _modes = new();
    private readonly SwatchPicker _accents = new() { Shape = SwatchShape.Circle };
    private readonly SwatchPicker _tones = new() { Shape = SwatchShape.Card };

    /// <summary>Paneli oluşturur.</summary>
    public ThemeFlyout()
    {
        DoubleBuffered = true;
        _header.Font = new Font(UiFonts.DisplaySemibold, 12F);
        _modeLabel.Font = _accentLabel.Font = _toneLabel.Font = new Font(UiFonts.Text, 9F);
        _modes.SetItems(ModeNames, ModeNames[0]);

        Controls.AddRange(new Control[] { _header, _modeLabel, _modes, _accentLabel, _accents, _toneLabel, _tones });

        _modes.SelectedIndexChanged += (_, _) => ModeSelected?.Invoke(this, (ThemeMode)_modes.SelectedIndex);
        _accents.SelectedKeyChanged += (_, _) => AccentSelected?.Invoke(this, _accents.SelectedKey ?? PalettePresets.SystemAccentKey);
        _tones.SelectedKeyChanged += (_, _) => ToneSelected?.Invoke(this, _tones.SelectedKey ?? PalettePresets.DefaultToneKey);

        Size = new Size(S(352), S(316));
    }

    /// <summary>Tema modu seçildiğinde tetiklenir.</summary>
    public event EventHandler<ThemeMode>? ModeSelected;

    /// <summary>Vurgu rengi seçildiğinde tetiklenir.</summary>
    public event EventHandler<string>? AccentSelected;

    /// <summary>Zemin tonu seçildiğinde tetiklenir.</summary>
    public event EventHandler<string>? ToneSelected;

    /// <inheritdoc />
    public void ApplyPalette(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        BackColor = palette.Surface;
        Invalidate(true);
    }

    /// <summary>Paneldeki seçimleri ve önizleme renklerini güncel ayarlarla eşitler (olay tetiklemez).</summary>
    public void Sync(ThemeMode mode, string accentKey, string toneKey, bool dark, ThemePalette current)
    {
        _modes.SetItems(ModeNames, ModeNames[(int)mode]);

        var accents = new List<SwatchItem>
        {
            new(PalettePresets.SystemAccentKey, "Windows vurgu rengi",
                SystemTheme.GetAccentColor(dark) ?? current.Accent, current.Surface, current.Text, "A"),
        };
        accents.AddRange(PalettePresets.Accents.Select(a =>
            new SwatchItem(a.Key, a.Name, dark ? a.ForDark : a.ForLight, current.Surface, current.Text)));
        _accents.SetItems(accents);
        _accents.SelectedKey = accentKey;

        _tones.SetItems(PalettePresets.Tones.Select(t =>
        {
            ThemePalette p = dark ? t.Dark : t.Light;
            return new SwatchItem(t.Key, t.Name, p.Background, p.Surface, p.Text);
        }));
        _tones.SelectedKey = toneKey;
    }

    /// <inheritdoc />
    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        int x = S(18);
        int w = Width - (2 * x);
        int y = S(14);

        _header.SetBounds(x - S(2), y, w, S(26));
        y += S(36);
        _modeLabel.SetBounds(x, y, w, S(18));
        y += S(20);
        _modes.SetBounds(x - S(2), y, w, S(38));
        y += S(48);
        _accentLabel.SetBounds(x, y, w, S(18));
        y += S(20);
        _accents.SetBounds(x - S(5), y, w + S(10), S(_accents.PreferredLogicalHeight));
        y += S(_accents.PreferredLogicalHeight + 6);
        _toneLabel.SetBounds(x, y, w, S(18));
        y += S(20);
        _tones.SetBounds(x - S(5), y, w + S(10), S(_tones.PreferredLogicalHeight));
    }

    private int S(int logical) => (int)Math.Round(logical * DeviceDpi / 96.0);
}
