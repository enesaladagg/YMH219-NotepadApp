using YMH219.NotepadApp.Theming;

namespace YMH219.NotepadApp.Interfaces;

/// <summary>
/// Temayı kendisi çizen özel kontrollerin uyguladığı sözleşme.
/// </summary>
/// <remarks>
/// Çok biçimlilik (polymorphism) örneği: <see cref="ThemeManager"/> her kontrolün türünü
/// tek tek bilmek zorunda kalmaz; <c>IThemeable</c> uygulayan her kontrole paleti verir,
/// kontrol kendini nasıl boyayacağına kendisi karar verir.
/// </remarks>
public interface IThemeable
{
    /// <summary>Verilen renk paletini kontrole uygular.</summary>
    /// <param name="palette">Uygulanacak palet.</param>
    void ApplyPalette(ThemePalette palette);
}
