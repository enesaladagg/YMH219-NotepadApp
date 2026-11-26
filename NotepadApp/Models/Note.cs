using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;

namespace YMH219.NotepadApp.Models;

/// <summary>
/// Uygulamanın temel alan (domain) nesnesi olan not.
/// </summary>
/// <remarks>
/// <para>
/// Kapsülleme (encapsulation): Tüm özelliklerin <c>set</c> erişimcisi <c>private</c>'tır.
/// Not yalnızca <see cref="Update"/>, <see cref="SetPinned"/> ve <see cref="Restore"/>
/// metotlarıyla değiştirilebilir; böylece <see cref="UpdatedAt"/> ve <see cref="ContentHash"/>
/// her zaman içerikle tutarlı kalır (sınıf değişmezi / class invariant).
/// </para>
/// <para>
/// Memento deseninde bu sınıf <b>Originator</b> rolündedir:
/// <see cref="CreateMemento"/> ile anlık görüntü üretir, <see cref="Restore"/> ile geri yükler.
/// </para>
/// </remarks>
public sealed class Note
{
    /// <summary>Başlık için izin verilen en fazla karakter sayısı.</summary>
    public const int MaxTitleLength = 120;

    /// <summary>Bir notta tutulabilecek en fazla etiket sayısı.</summary>
    public const int MaxTagCount = 20;

    /// <summary>Kategori boş bırakıldığında kullanılan varsayılan değer.</summary>
    public const string DefaultCategory = "Genel";

    /// <summary>Başlık boş bırakıldığında kullanılan varsayılan değer.</summary>
    public const string UntitledTitle = "Başlıksız Not";

    private readonly List<string> _tags = new();

    /// <summary>
    /// Kullanıcı arayüzünden yeni bir not oluşturur. Kimlik ve tarihler otomatik atanır.
    /// </summary>
    /// <param name="title">Not başlığı (boşsa <see cref="UntitledTitle"/> kullanılır).</param>
    /// <param name="content">Not içeriği.</param>
    /// <param name="category">Kategori (boşsa <see cref="DefaultCategory"/>).</param>
    /// <param name="tags">Etiketler (normalize edilir, tekrarlar atılır).</param>
    public Note(string? title, string? content, string? category = null, IEnumerable<string>? tags = null)
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.Now;
        UpdatedAt = CreatedAt;
        ApplyValues(title, content, category, tags);
        ContentHash = ComputeHash();
    }

    /// <summary>
    /// JSON'dan geri yükleme (deserialization) için kullanılan kurucu.
    /// Eksik veya hatalı alanlara karşı savunmacı (defensive) davranır.
    /// </summary>
    [JsonConstructor]
    public Note(Guid id, string? title, string? content, string? category, IReadOnlyList<string>? tags,
                bool isPinned, DateTime createdAt, DateTime updatedAt, string? contentHash)
    {
        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        CreatedAt = createdAt == default ? DateTime.Now : createdAt;
        UpdatedAt = updatedAt < CreatedAt ? CreatedAt : updatedAt;
        IsPinned = isPinned;
        ApplyValues(title, content, category, tags);
        ContentHash = contentHash ?? string.Empty;
    }

    /// <summary>Notun benzersiz kimliği.</summary>
    public Guid Id { get; }

    /// <summary>Not başlığı.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Not içeriği (düz metin).</summary>
    public string Content { get; private set; } = string.Empty;

    /// <summary>Notun kategorisi (ör. Ders, İş, Kişisel).</summary>
    public string Category { get; private set; } = DefaultCategory;

    /// <summary>Notun etiketleri. Dışarıya salt-okunur olarak açılır.</summary>
    public IReadOnlyList<string> Tags => _tags.AsReadOnly();

    /// <summary>Not sabitlenmişse <c>true</c>; sabit notlar listede her zaman üstte görünür.</summary>
    public bool IsPinned { get; private set; }

    /// <summary>Notun oluşturulma zamanı (yerel saat).</summary>
    public DateTime CreatedAt { get; }

    /// <summary>İçeriğin en son değiştirildiği zaman (yerel saat).</summary>
    public DateTime UpdatedAt { get; private set; }

    /// <summary>
    /// Başlık, içerik, kategori ve etiketlerden hesaplanan SHA-256 özeti (hex).
    /// Dosya harici olarak değiştirilmişse yükleme sırasında tespit edilmesini sağlar.
    /// </summary>
    public string ContentHash { get; private set; } = string.Empty;

    /// <summary>
    /// Virgül veya noktalı virgülle ayrılmış etiket metnini listeye çevirir.
    /// </summary>
    /// <param name="raw">Ör. <c>"ders, #oop; sınav"</c>.</param>
    /// <returns>Normalize edilmiş etiket listesi.</returns>
    public static IReadOnlyList<string> ParseTags(string? raw) =>
        NormalizeTags(raw?.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>
    /// Notun düzenlenebilir alanlarını günceller.
    /// </summary>
    /// <returns>
    /// Gerçekten bir değişiklik olduysa <c>true</c>. Değişiklik yoksa tarih ve özet güncellenmez.
    /// </returns>
    public bool Update(string? title, string? content, string? category, IEnumerable<string>? tags)
    {
        string newTitle = NormalizeTitle(title);
        string newContent = content ?? string.Empty;
        string newCategory = NormalizeCategory(category);
        IReadOnlyList<string> newTags = NormalizeTags(tags);

        bool changed = newTitle != Title
                       || newContent != Content
                       || newCategory != Category
                       || !newTags.SequenceEqual(_tags);
        if (!changed)
        {
            return false;
        }

        Title = newTitle;
        Content = newContent;
        Category = newCategory;
        _tags.Clear();
        _tags.AddRange(newTags);
        Touch();
        return true;
    }

    /// <summary>Notun sabitlenme durumunu ayarlar. İçerik tarihi değişmez.</summary>
    /// <returns>Durum değiştiyse <c>true</c>.</returns>
    public bool SetPinned(bool pinned)
    {
        if (IsPinned == pinned)
        {
            return false;
        }

        IsPinned = pinned;
        return true;
    }

    /// <summary>Notun o anki düzenlenebilir durumunun değişmez bir kopyasını (memento) üretir.</summary>
    public NoteMemento CreateMemento() =>
        new(Title, Content, Category, _tags.ToArray(), UpdatedAt);

    /// <summary>Notu daha önce alınmış bir anlık görüntüye geri döndürür.</summary>
    /// <param name="memento">Geri yüklenecek sürüm.</param>
    public void Restore(NoteMemento memento)
    {
        ArgumentNullException.ThrowIfNull(memento);
        ApplyValues(memento.Title, memento.Content, memento.Category, memento.Tags);
        Touch();
    }

    /// <summary>Kayıtlı <see cref="ContentHash"/> değeri güncel içerikle eşleşiyor mu?</summary>
    public bool VerifyIntegrity() =>
        string.Equals(ContentHash, ComputeHash(), StringComparison.OrdinalIgnoreCase);

    /// <summary>Özeti mevcut içerikten yeniden hesaplar (yalnızca depo katmanı kullanır).</summary>
    internal void RefreshHash() => ContentHash = ComputeHash();

    /// <inheritdoc />
    public override string ToString() => Title;

    private void Touch()
    {
        UpdatedAt = DateTime.Now;
        ContentHash = ComputeHash();
    }

    private void ApplyValues(string? title, string? content, string? category, IEnumerable<string>? tags)
    {
        Title = NormalizeTitle(title);
        Content = content ?? string.Empty;
        Category = NormalizeCategory(category);
        _tags.Clear();
        _tags.AddRange(NormalizeTags(tags));
    }

    private string ComputeHash()
    {
        // \u001F (Unit Separator) alanların birbirine karışmasını önler: ("ab","c") ≠ ("a","bc").
        string canonical = string.Join('\u001F', Title, Content, Category, string.Join(',', _tags));
        byte[] digest = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return Convert.ToHexString(digest);
    }

    private static string NormalizeTitle(string? title)
    {
        string value = (title ?? string.Empty).Trim();
        if (value.Length == 0)
        {
            return UntitledTitle;
        }

        return value.Length > MaxTitleLength ? value[..MaxTitleLength] : value;
    }

    private static string NormalizeCategory(string? category) =>
        string.IsNullOrWhiteSpace(category) ? DefaultCategory : category.Trim();

    private static IReadOnlyList<string> NormalizeTags(IEnumerable<string>? tags)
    {
        if (tags is null)
        {
            return Array.Empty<string>();
        }

        return tags
            .Where(t => t is not null)
            .Select(t => t.Trim().TrimStart('#').Trim())
            .Where(t => t.Length > 0)
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .Take(MaxTagCount)
            .ToArray();
    }
}
