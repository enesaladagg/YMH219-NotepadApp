using YMH219.NotepadApp.Interfaces;
using YMH219.NotepadApp.Models;

namespace YMH219.NotepadApp.Services;

/// <summary>
/// Not uygulamasının iş mantığı katmanı (Service Layer).
/// </summary>
/// <remarks>
/// Sorumluluklar: CRUD, arama/filtreleme, sabitleme sıralaması, oturum içi sürüm geçmişi
/// (Memento Caretaker), kirli (dirty) durum takibi ve otomatik yedekleme.
/// Kullanıcı arayüzünden tamamen bağımsızdır; depoya yalnızca <see cref="INoteRepository"/>
/// üzerinden erişir (constructor injection).
/// </remarks>
public sealed class NoteManager
{
    /// <summary>Not başına tutulacak en fazla geçmiş sürüm.</summary>
    public const int MaxHistoryDepth = 50;

    /// <summary>Yedek klasöründe saklanacak en fazla yedek dosyası.</summary>
    public const int BackupsToKeep = 10;

    /// <summary>Hiç not olmasa bile sunulan varsayılan kategoriler.</summary>
    public static readonly IReadOnlyList<string> DefaultCategories =
        new[] { "Genel", "Ders", "İş", "Kişisel", "Fikir" };

    private readonly INoteRepository _repository;
    private readonly List<Note> _notes = new();

    /// <summary>Caretaker: her not için ayrı bir geri alma yığını.</summary>
    private readonly Dictionary<Guid, Stack<NoteMemento>> _history = new();

    /// <summary>Yeni bir yönetici oluşturur.</summary>
    /// <param name="repository">Kullanılacak depo (bağımlılık enjeksiyonu).</param>
    public NoteManager(INoteRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    /// <summary>Diske yazılmamış değişiklik varsa <c>true</c>.</summary>
    public bool IsDirty { get; private set; }

    /// <summary>Toplam not sayısı.</summary>
    public int Count => _notes.Count;

    /// <summary>Ana veri dosyasının yolu.</summary>
    public string StoragePath => _repository.StoragePath;

    /// <summary>Notları depodan yükler ve oturum geçmişini sıfırlar.</summary>
    public LoadResult Load()
    {
        LoadResult result = _repository.Load();
        _notes.Clear();
        _history.Clear();
        _notes.AddRange(result.Notes);

        // Kurtarılan veya özeti yenilenen veriyi hemen kalıcı hale getirmek için kirli işaretle.
        IsDirty = result.Status is LoadStatus.RecoveredFromTemp or LoadStatus.RecoveredFromCorruption
                  || result.IntegrityWarnings > 0;
        return result;
    }

    /// <summary>Tüm notları diske kaydeder.</summary>
    public void Save()
    {
        _repository.Save(_notes.AsReadOnly());
        IsDirty = false;
    }

    /// <summary>Otomatik yedek almayı dener; hata durumunda istisna yerine mesaj döndürür.</summary>
    /// <param name="error">Başarısızlık nedeni.</param>
    /// <returns>Yedek dosyasının yolu veya <c>null</c>.</returns>
    public string? TryCreateBackup(out string? error)
    {
        try
        {
            error = null;
            return _repository.CreateBackup(BackupsToKeep);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            error = ex.Message;
            return null;
        }
    }

    /// <summary>Kimliğe göre not bulur.</summary>
    public Note? Find(Guid id) => _notes.Find(n => n.Id == id);

    /// <summary>Yeni boş bir not oluşturur ve listeye ekler.</summary>
    /// <param name="category">Başlangıç kategorisi (isteğe bağlı).</param>
    public Note Create(string? category = null)
    {
        var note = new Note("Yeni Not", string.Empty, category);
        _notes.Add(note);
        IsDirty = true;
        return note;
    }

    /// <summary>
    /// Notu günceller. Değişiklik olursa önceki hali geçmiş yığınına itilir.
    /// </summary>
    /// <returns>Not gerçekten değiştiyse <c>true</c>.</returns>
    public bool Update(Guid id, string? title, string? content, string? category, IEnumerable<string>? tags)
    {
        Note note = Require(id);
        NoteMemento snapshot = note.CreateMemento();
        if (!note.Update(title, content, category, tags))
        {
            return false;
        }

        PushHistory(id, snapshot);
        IsDirty = true;
        return true;
    }

    /// <summary>Notun bu oturumda dönülebilecek önceki sürümü var mı?</summary>
    public bool CanRevert(Guid id) => HistoryCount(id) > 0;

    /// <summary>Notun bu oturumdaki geçmiş sürüm sayısı.</summary>
    public int HistoryCount(Guid id) => _history.TryGetValue(id, out Stack<NoteMemento>? s) ? s.Count : 0;

    /// <summary>Notu bir önceki sürümüne döndürür ("Önceki Sürüme Dön").</summary>
    /// <returns>Geri yüklenen sürüm; geçmiş yoksa <c>null</c>.</returns>
    public NoteMemento? Revert(Guid id)
    {
        if (!_history.TryGetValue(id, out Stack<NoteMemento>? stack) || stack.Count == 0)
        {
            return null;
        }

        NoteMemento memento = stack.Pop();
        Require(id).Restore(memento);
        IsDirty = true;
        return memento;
    }

    /// <summary>Notu ve geçmişini siler.</summary>
    /// <returns>Not bulunup silindiyse <c>true</c>.</returns>
    public bool Delete(Guid id)
    {
        bool removed = _notes.RemoveAll(n => n.Id == id) > 0;
        _history.Remove(id);
        if (removed)
        {
            IsDirty = true;
        }

        return removed;
    }

    /// <summary>Notun sabitlenme durumunu tersine çevirir.</summary>
    /// <returns>Yeni durum (sabitlendiyse <c>true</c>).</returns>
    public bool TogglePin(Guid id)
    {
        Note note = Require(id);
        note.SetPinned(!note.IsPinned);
        IsDirty = true;
        return note.IsPinned;
    }

    /// <summary>
    /// Arama metni ve kategoriye göre filtrelenmiş, sıralanmış not listesi döndürür.
    /// </summary>
    /// <param name="searchText">
    /// Boşlukla ayrılmış kelimeler (VE mantığı). <c>#etiket</c> biçimindeki kelimeler yalnızca etiketlerde aranır.
    /// </param>
    /// <param name="category">Kategori filtresi; <c>null</c> ise tüm kategoriler.</param>
    /// <returns>Önce sabit notlar, sonra en son güncellenenler.</returns>
    public IReadOnlyList<Note> Query(string? searchText, string? category)
    {
        IEnumerable<Note> query = _notes;

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(n => string.Equals(n.Category, category, StringComparison.CurrentCultureIgnoreCase));
        }

        string[] tokens = (searchText ?? string.Empty)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (tokens.Length > 0)
        {
            query = query.Where(n => tokens.All(t => Matches(n, t)));
        }

        return query
            .OrderByDescending(n => n.IsPinned)
            .ThenByDescending(n => n.UpdatedAt)
            .ToList();
    }

    /// <summary>Varsayılan ve kullanılmış kategorilerin alfabetik, tekil listesi.</summary>
    public IReadOnlyList<string> GetCategories() =>
        DefaultCategories
            .Concat(_notes.Select(n => n.Category))
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .OrderBy(c => c, StringComparer.CurrentCulture)
            .ToList();

    private static bool Matches(Note note, string token)
    {
        const StringComparison cmp = StringComparison.CurrentCultureIgnoreCase;

        if (token.StartsWith('#'))
        {
            string tag = token[1..];
            return tag.Length == 0 || note.Tags.Any(t => t.Contains(tag, cmp));
        }

        return note.Title.Contains(token, cmp)
               || note.Content.Contains(token, cmp)
               || note.Category.Contains(token, cmp)
               || note.Tags.Any(t => t.Contains(token, cmp));
    }

    private void PushHistory(Guid id, NoteMemento snapshot)
    {
        if (!_history.TryGetValue(id, out Stack<NoteMemento>? stack))
        {
            stack = new Stack<NoteMemento>();
            _history[id] = stack;
        }

        stack.Push(snapshot);

        if (stack.Count > MaxHistoryDepth)
        {
            // Stack en yeniden eskiye numaralanır: en yeni N öğeyi alıp ters çevirerek yeniden kur.
            _history[id] = new Stack<NoteMemento>(stack.Take(MaxHistoryDepth).Reverse());
        }
    }

    private Note Require(Guid id) =>
        Find(id) ?? throw new KeyNotFoundException($"Not bulunamadı: {id}");
}
