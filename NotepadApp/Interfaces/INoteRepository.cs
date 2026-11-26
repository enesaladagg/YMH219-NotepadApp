using YMH219.NotepadApp.Models;

namespace YMH219.NotepadApp.Interfaces;

/// <summary>
/// Notların kalıcı olarak saklanmasını soyutlayan depo (Repository) sözleşmesi.
/// </summary>
/// <remarks>
/// İş mantığı (<see cref="Services.NoteManager"/>) yalnızca bu arayüzü tanır
/// (Dependency Inversion). Böylece JSON yerine SQLite veya bulut depolama eklemek,
/// ya da birim testlerde sahte (in-memory) bir depo kullanmak için iş mantığına dokunulmaz.
/// </remarks>
public interface INoteRepository
{
    /// <summary>Ana veri dosyasının tam yolu.</summary>
    string StoragePath { get; }

    /// <summary>
    /// Notları yükler. Bozuk/eksik dosya durumunda <b>istisna fırlatmaz</b>;
    /// durumu <see cref="LoadResult.Status"/> ile bildirir.
    /// </summary>
    LoadResult Load();

    /// <summary>Tüm notları atomik olarak kaydeder.</summary>
    /// <param name="notes">Kaydedilecek notlar.</param>
    /// <exception cref="IOException">Disk hatası.</exception>
    /// <exception cref="UnauthorizedAccessException">Yazma izni yok.</exception>
    /// <exception cref="InvalidOperationException">Yazma koruması etkin.</exception>
    /// <exception cref="InvalidDataException">Yazılan dosya doğrulanamadı.</exception>
    void Save(IReadOnlyCollection<Note> notes);

    /// <summary>Ana dosyanın zaman damgalı bir kopyasını yedek klasörüne alır.</summary>
    /// <param name="keepLast">Saklanacak en fazla yedek sayısı; eskiler silinir.</param>
    /// <returns>Oluşturulan yedeğin yolu; ana dosya yoksa <c>null</c>.</returns>
    string? CreateBackup(int keepLast);
}
