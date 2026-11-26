namespace YMH219.NotepadApp.Models;

/// <summary>
/// Bir notun belirli bir andaki düzenlenebilir durumunun değişmez (immutable) kopyası.
/// </summary>
/// <remarks>
/// Memento tasarım deseninin <b>Memento</b> rolü. <c>record</c> kullanıldığı için
/// oluşturulduktan sonra değiştirilemez; geçmiş sürümler güvenle saklanır.
/// <b>Caretaker</b> rolünü <see cref="Services.NoteManager"/> içindeki
/// <c>Stack&lt;NoteMemento&gt;</c> üstlenir.
/// </remarks>
/// <param name="Title">O anki başlık.</param>
/// <param name="Content">O anki içerik.</param>
/// <param name="Category">O anki kategori.</param>
/// <param name="Tags">O anki etiketler.</param>
/// <param name="VersionTimestamp">Bu sürümün ait olduğu son güncelleme zamanı.</param>
public sealed record NoteMemento(
    string Title,
    string Content,
    string Category,
    IReadOnlyList<string> Tags,
    DateTime VersionTimestamp);
