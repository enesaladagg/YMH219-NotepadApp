using YMH219.NotepadApp.Models;

namespace YMH219.NotepadApp.Interfaces;

/// <summary>
/// Yazım denetimi sözleşmesi.
/// </summary>
/// <remarks>
/// Arayüz, uygulamayı belirli bir denetleyiciye bağlamaz: bugün Windows'un yerleşik
/// denetleyicisi kullanılıyor; yarın Hunspell veya bir web servisi aynı arayüzle takılabilir.
/// </remarks>
public interface ISpellCheckService
{
    /// <summary>Denetleyici kullanılabilir durumda mı?</summary>
    bool IsAvailable { get; }

    /// <summary>Etkin dilin etiketi (ör. "tr-TR").</summary>
    string? LanguageTag { get; }

    /// <summary>Etkin dilin görünen adı (ör. "Türkçe").</summary>
    string LanguageName { get; }

    /// <summary>Sistemde sözlüğü yüklü olan diller.</summary>
    IReadOnlyList<string> SupportedLanguages { get; }

    /// <summary>Denetim dilini değiştirmeyi dener.</summary>
    /// <returns>Dil destekleniyorsa ve etkinleştirildiyse <c>true</c>.</returns>
    bool TrySetLanguage(string languageTag);

    /// <summary>Metni denetler.</summary>
    IReadOnlyList<SpellingIssue> Check(string text);

    /// <summary>Bir kelime için düzeltme önerileri döndürür.</summary>
    IReadOnlyList<string> Suggest(string word, int max = 6);

    /// <summary>Kelimeyi kullanıcı sözlüğüne kalıcı olarak ekler.</summary>
    void AddToDictionary(string word);

    /// <summary>Kelimeyi bu oturum boyunca yok sayar.</summary>
    void Ignore(string word);
}
