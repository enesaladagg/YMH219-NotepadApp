namespace YMH219.NotepadApp.Models;

/// <summary>Yazım denetleyicisinin önerdiği düzeltme türü.</summary>
public enum SpellingAction
{
    /// <summary>Eylem yok.</summary>
    None = 0,

    /// <summary>Kelime sözlükte yok; öneriler sunulmalı.</summary>
    GetSuggestions = 1,

    /// <summary>Kelime kesin bir karşılıkla değiştirilmeli (ör. otomatik düzeltme).</summary>
    Replace = 2,

    /// <summary>Kelime silinmeli (ör. art arda tekrarlanan kelime: "ve ve").</summary>
    Delete = 3,
}

/// <summary>Metindeki tek bir yazım sorunu.</summary>
/// <param name="Start">Metin içindeki başlangıç sırası.</param>
/// <param name="Length">Karakter uzunluğu.</param>
/// <param name="Word">Sorunlu kelime.</param>
/// <param name="Action">Önerilen düzeltme türü.</param>
/// <param name="Replacement">Kesin karşılık (yalnızca <see cref="SpellingAction.Replace"/> için).</param>
public sealed record SpellingIssue(int Start, int Length, string Word, SpellingAction Action, string? Replacement)
{
    /// <summary>Bitiş sırası (hariç).</summary>
    public int End => Start + Length;
}
