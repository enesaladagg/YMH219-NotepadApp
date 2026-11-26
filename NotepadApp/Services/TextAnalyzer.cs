namespace YMH219.NotepadApp.Services;

/// <summary>Bir metnin istatistikleri.</summary>
/// <param name="Words">Kelime sayısı.</param>
/// <param name="Characters">Karakter sayısı (<c>\r</c> hariç).</param>
/// <param name="CharactersWithoutSpaces">Boşluk olmayan karakter sayısı.</param>
/// <param name="ReadingTime">Tahmini okuma süresi.</param>
public readonly record struct TextStatistics(int Words, int Characters, int CharactersWithoutSpaces, TimeSpan ReadingTime);

/// <summary>Kelime/karakter sayısı ve tahmini okuma süresi hesaplayan yardımcı sınıf.</summary>
public static class TextAnalyzer
{
    /// <summary>Ortalama sessiz okuma hızı (kelime/dakika).</summary>
    public const int WordsPerMinute = 200;

    /// <summary>Metni tek geçişte (O(n)) analiz eder; ara dizi/string üretmez.</summary>
    public static TextStatistics Analyze(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new TextStatistics(0, 0, 0, TimeSpan.Zero);
        }

        int words = 0, characters = 0, nonWhitespace = 0;
        bool inWord = false;

        foreach (char c in text)
        {
            if (c == '\r')
            {
                continue; // Windows satır sonu (\r\n) tek karakter sayılsın.
            }

            characters++;
            if (char.IsWhiteSpace(c))
            {
                inWord = false;
            }
            else
            {
                nonWhitespace++;
                if (!inWord)
                {
                    words++;
                    inWord = true;
                }
            }
        }

        return new TextStatistics(words, characters, nonWhitespace,
            TimeSpan.FromMinutes(words / (double)WordsPerMinute));
    }

    /// <summary>Okuma süresini kısa ve okunur biçimde döndürür (ör. "~3 dk", "~20 sn").</summary>
    public static string FormatReadingTime(TimeSpan time)
    {
        if (time <= TimeSpan.Zero)
        {
            return "0 sn";
        }

        if (time.TotalMinutes < 1)
        {
            return $"~{Math.Max(1, (int)Math.Round(time.TotalSeconds))} sn";
        }

        return $"~{(int)Math.Ceiling(time.TotalMinutes)} dk";
    }
}
