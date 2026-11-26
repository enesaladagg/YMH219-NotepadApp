using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using YMH219.NotepadApp.Interfaces;
using YMH219.NotepadApp.Models;

namespace YMH219.NotepadApp.Services;

/// <summary>
/// Windows'un yerleşik Yazım Denetimi API'si (Windows 8+) üzerinden çalışan denetleyici.
/// Windows 11 Not Defteri ve Edge de aynı altyapıyı kullanır; ek sözlük dosyası gerekmez.
/// </summary>
/// <remarks>
/// API bir COM arayüzüdür; aşağıdaki <c>[ComImport]</c> tanımları yalnızca kullanılan
/// metotları içerir (vtable sırası korunarak). Herhangi bir COM hatasında denetleyici
/// sessizce devre dışı kalır; uygulama asla çökmez.
/// </remarks>
public sealed class WindowsSpellChecker : ISpellCheckService, IDisposable
{
    private const int MaxIssues = 1000;
    private const int MaxTextLength = 200_000;
    private static readonly Guid FactoryClsid = new("7AB36653-1796-484B-BDFA-E74F1DB7C1DC");

    private readonly ISpellCheckerFactory? _factory;
    private ISpellChecker? _checker;

    /// <summary>Denetleyiciyi oluşturur; tercih edilen dil yoksa Türkçe → sistem dili → İngilizce denenir.</summary>
    /// <param name="preferredLanguage">Tercih edilen dil etiketi.</param>
    public WindowsSpellChecker(string? preferredLanguage)
    {
        try
        {
            Type? type = Type.GetTypeFromCLSID(FactoryClsid);
            _factory = type is null ? null : Activator.CreateInstance(type) as ISpellCheckerFactory;
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or NotSupportedException)
        {
            _factory = null;
        }

        SupportedLanguages = ReadSupportedLanguages();
        _ = (preferredLanguage is not null && TrySetLanguage(preferredLanguage))
            || TrySetLanguage("tr-TR")
            || TrySetLanguage(CultureInfo.CurrentUICulture.Name)
            || TrySetLanguage("en-US");
    }

    /// <inheritdoc />
    public bool IsAvailable => _checker is not null;

    /// <inheritdoc />
    public string? LanguageTag { get; private set; }

    /// <inheritdoc />
    public string LanguageName => LanguageTag is null ? "Yok" : DisplayName(LanguageTag);

    /// <inheritdoc />
    public IReadOnlyList<string> SupportedLanguages { get; }

    /// <summary>Dil etiketini kullanıcıya gösterilecek ada çevirir (ör. "tr-TR" → "Türkçe (Türkiye)").</summary>
    public static string DisplayName(string tag)
    {
        try
        {
            string name = CultureInfo.GetCultureInfo(tag).NativeName;
            return name.Length > 0 ? char.ToUpper(name[0], CultureInfo.CurrentCulture) + name[1..] : tag;
        }
        catch (CultureNotFoundException)
        {
            return tag;
        }
    }

    /// <inheritdoc />
    public bool TrySetLanguage(string languageTag)
    {
        if (_factory is null || string.IsNullOrWhiteSpace(languageTag))
        {
            return false;
        }

        try
        {
            if (!_factory.IsSupported(languageTag))
            {
                return false;
            }

            ISpellChecker created = _factory.CreateSpellChecker(languageTag);
            Release(_checker);
            _checker = created;
            LanguageTag = languageTag;
            return true;
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or ArgumentException)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<SpellingIssue> Check(string text)
    {
        var issues = new List<SpellingIssue>();
        if (_checker is null || string.IsNullOrEmpty(text))
        {
            return issues;
        }

        string input = text.Length > MaxTextLength ? text[..MaxTextLength] : text;
        IEnumSpellingError? errors = null;
        try
        {
            errors = _checker.Check(input);
            while (issues.Count < MaxIssues && errors.Next(out ISpellingError? error) == 0 && error is not null)
            {
                try
                {
                    int start = (int)error.GetStartIndex();
                    int length = (int)error.GetLength();
                    var action = (SpellingAction)error.GetCorrectiveAction();
                    string? replacement = action == SpellingAction.Replace ? error.GetReplacement() : null;
                    if (length > 0 && start >= 0 && start + length <= input.Length)
                    {
                        issues.Add(new SpellingIssue(start, length, input.Substring(start, length), action, replacement));
                    }
                }
                finally
                {
                    Release(error);
                }
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException)
        {
            // Denetim başarısız olursa hata gösterme; metin altı çizilmeden kalır.
        }
        finally
        {
            Release(errors);
        }

        return issues;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Suggest(string word, int max = 6)
    {
        var result = new List<string>();
        if (_checker is null || string.IsNullOrWhiteSpace(word))
        {
            return result;
        }

        IEnumString? suggestions = null;
        try
        {
            suggestions = _checker.Suggest(word);
            var buffer = new string[1];
            while (result.Count < max && suggestions.Next(1, buffer, IntPtr.Zero) == 0)
            {
                if (!string.IsNullOrEmpty(buffer[0]))
                {
                    result.Add(buffer[0]);
                }
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException)
        {
            // Öneri alınamazsa boş liste.
        }
        finally
        {
            Release(suggestions);
        }

        return result;
    }

    /// <inheritdoc />
    public void AddToDictionary(string word)
    {
        try
        {
            _checker?.Add(word);
        }
        catch (COMException)
        {
            // Kullanıcı sözlüğüne yazılamadı; kritik değil.
        }
    }

    /// <inheritdoc />
    public void Ignore(string word)
    {
        try
        {
            _checker?.Ignore(word);
        }
        catch (COMException)
        {
            // Yok sayma başarısız; kritik değil.
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Release(_checker);
        _checker = null;
        Release(_factory);
    }

    private IReadOnlyList<string> ReadSupportedLanguages()
    {
        var languages = new List<string>();
        if (_factory is null)
        {
            return languages;
        }

        IEnumString? list = null;
        try
        {
            list = _factory.GetSupportedLanguages();
            var buffer = new string[1];
            while (list.Next(1, buffer, IntPtr.Zero) == 0)
            {
                if (!string.IsNullOrEmpty(buffer[0]))
                {
                    languages.Add(buffer[0]);
                }
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException)
        {
            // Liste okunamadı.
        }
        finally
        {
            Release(list);
        }

        return languages;
    }

    private static void Release(object? comObject)
    {
        if (comObject is not null && Marshal.IsComObject(comObject))
        {
            Marshal.ReleaseComObject(comObject);
        }
    }

    // ───────────── COM tanımları (spellcheck.h) ─────────────

    [ComImport, Guid("8E018A9D-2415-4677-BF08-794EA61F94BB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpellCheckerFactory
    {
        IEnumString GetSupportedLanguages();

        [return: MarshalAs(UnmanagedType.Bool)]
        bool IsSupported([MarshalAs(UnmanagedType.LPWStr)] string languageTag);

        ISpellChecker CreateSpellChecker([MarshalAs(UnmanagedType.LPWStr)] string languageTag);
    }

    [ComImport, Guid("B6FD0B71-E2BC-4653-8D05-F197E412770B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpellChecker
    {
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetLanguageTag();

        IEnumSpellingError Check([MarshalAs(UnmanagedType.LPWStr)] string text);

        IEnumString Suggest([MarshalAs(UnmanagedType.LPWStr)] string word);

        void Add([MarshalAs(UnmanagedType.LPWStr)] string word);

        void Ignore([MarshalAs(UnmanagedType.LPWStr)] string word);
    }

    [ComImport, Guid("803E3BD4-2828-4410-8290-418D1D73C762"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IEnumSpellingError
    {
        [PreserveSig]
        int Next(out ISpellingError? value);
    }

    [ComImport, Guid("B7C82D61-FBE8-4B47-9B27-6C0D2E0DE0A3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpellingError
    {
        uint GetStartIndex();

        uint GetLength();

        int GetCorrectiveAction();

        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetReplacement();
    }
}
