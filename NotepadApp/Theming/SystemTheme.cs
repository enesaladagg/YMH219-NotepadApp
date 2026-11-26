using System.Security;
using Microsoft.Win32;

namespace YMH219.NotepadApp.Theming;

/// <summary>Windows'un tema (açık/koyu) ve vurgu rengi tercihlerini okur.</summary>
public static class SystemTheme
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string AccentKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent";

    /// <summary>Windows uygulamalar için açık tema kullanıyorsa <c>true</c>.</summary>
    public static bool AppsUseLightTheme()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            return key?.GetValue("AppsUseLightTheme") is not int value || value != 0;
        }
        catch (Exception ex) when (ex is SecurityException or IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    /// <summary>
    /// Sistem vurgu renginin temaya uygun tonunu döndürür.
    /// WinUI kuralı: koyu temada "Light 2", açık temada "Dark 1" tonu kullanılır.
    /// </summary>
    /// <param name="forDarkTheme">Koyu tema için mi?</param>
    /// <returns>Renk; okunamazsa <c>null</c>.</returns>
    public static Color? GetAccentColor(bool forDarkTheme)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(AccentKey);
            if (key?.GetValue("AccentPalette") is byte[] palette && palette.Length >= 32)
            {
                int i = (forDarkTheme ? 1 : 4) * 4; // Her renk 4 bayt: R, G, B, A
                return Color.FromArgb(palette[i], palette[i + 1], palette[i + 2]);
            }
        }
        catch (Exception ex) when (ex is SecurityException or IOException or UnauthorizedAccessException)
        {
            // Sessizce uygulamanın kendi vurgu rengine düş.
        }

        return null;
    }
}
