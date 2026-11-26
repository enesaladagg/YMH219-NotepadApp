namespace YMH219.NotepadApp.Models;

/// <summary>
/// <c>notes.json</c> dosyasının kök nesnesi (kalıcılık zarfı / persistence envelope).
/// </summary>
/// <remarks>
/// Notları çıplak bir dizi yerine bir zarf içinde saklamak, ileride dosya biçimi
/// değiştiğinde <see cref="SchemaVersion"/> üzerinden geriye dönük uyumluluk sağlar.
/// </remarks>
public sealed class NotesDocument
{
    /// <summary>Uygulamanın yazdığı güncel şema sürümü.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>Dosyanın şema sürümü.</summary>
    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    /// <summary>Dosyanın en son kaydedildiği zaman.</summary>
    public DateTime SavedAt { get; set; }

    /// <summary>Notlar. Elle düzenlenmiş dosyalarda <c>null</c> öğeler olabilir; yüklemede ayıklanır.</summary>
    public List<Note?>? Notes { get; set; }
}
