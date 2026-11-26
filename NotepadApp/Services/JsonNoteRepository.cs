using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using YMH219.NotepadApp.Interfaces;
using YMH219.NotepadApp.Models;

namespace YMH219.NotepadApp.Services;

/// <summary>
/// Notları <c>System.Text.Json</c> ile tek bir JSON dosyasında saklayan, çökmeye dayanıklı depo.
/// </summary>
/// <remarks>
/// <para><b>Atomik yazma:</b> Veri önce <c>notes.json.tmp</c> dosyasına yazılır, diske boşaltılır,
/// geri okunarak doğrulanır ve ancak ondan sonra <see cref="File.Replace(string, string, string?)"/>
/// ile ana dosyanın yerine geçirilir. Yazma sırasında elektrik kesilse bile ana dosya ya eski
/// ya da yeni haliyle bütün kalır; asla yarım kalmaz.</para>
/// <para><b>Kurtarma:</b> Ana dosya bozuksa <c>notes_corrupted_yyyyMMdd_HHmmss.bak</c> olarak
/// karantinaya alınır. Bir önceki sağlam nesil (<c>notes.json.bak</c>) varsa o yüklenir,
/// yoksa temiz bir liste başlatılır.</para>
/// </remarks>
public sealed class JsonNoteRepository : INoteRepository
{
    private const string DataFileName = "notes.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        // Türkçe karakterlerin ş gibi kaçışlanmadan, okunur şekilde yazılması için.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly string _directory;

    /// <summary>
    /// Dosya okunamadığında (izin/kilit) <c>true</c> olur ve <see cref="Save"/> çağrıları reddedilir.
    /// Amaç: okunamayan ama aslında sağlam olabilecek dosyanın üzerine boş liste yazmamak.
    /// </summary>
    private bool _writeProtected;

    /// <summary>Yeni bir depo örneği oluşturur.</summary>
    /// <param name="directory">Veri dosyalarının tutulacağı klasör.</param>
    public JsonNoteRepository(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new ArgumentException("Veri klasörü boş olamaz.", nameof(directory));
        }

        _directory = directory;
        StoragePath = Path.Combine(directory, DataFileName);
    }

    /// <summary>Varsayılan veri klasörü: <c>%AppData%\YMH219-NotepadApp</c>.</summary>
    public static string DefaultDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YMH219-NotepadApp");

    /// <inheritdoc />
    public string StoragePath { get; }

    /// <summary>Zaman damgalı yedeklerin tutulduğu klasör.</summary>
    public string BackupDirectory => Path.Combine(_directory, "backups");

    private string TempPath => StoragePath + ".tmp";

    private string PreviousGenerationPath => StoragePath + ".bak";

    /// <inheritdoc />
    public LoadResult Load()
    {
        try
        {
            Directory.CreateDirectory(_directory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _writeProtected = true;
            return Empty(LoadStatus.StorageUnavailable, $"Veri klasörü oluşturulamadı: {ex.Message}");
        }

        // 1) Ana dosya yok: ya ilk çalıştırma ya da "tmp yazıldı, yer değiştirme yapılamadı" çökmesi.
        if (!File.Exists(StoragePath))
        {
            if (File.Exists(TempPath) && TryReadDocument(TempPath, out NotesDocument? fromTemp))
            {
                TryPromoteTempFile();
                return Build(fromTemp, LoadStatus.RecoveredFromTemp,
                    "Önceki oturum kayıt sırasında kesilmiş görünüyor. Notlar geçici dosyadan kurtarıldı.");
            }

            return Empty(LoadStatus.NewStore);
        }

        // 2) Normal yol.
        try
        {
            return Build(ReadDocument(StoragePath), LoadStatus.Loaded, null);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidDataException)
        {
            return RecoverFromCorruption(ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _writeProtected = true;
            return Empty(LoadStatus.StorageUnavailable,
                $"Not dosyası okunamadı ({ex.Message}). Verilerinizi korumak için bu oturumda kayıt devre dışı bırakıldı.");
        }
    }

    /// <inheritdoc />
    public void Save(IReadOnlyCollection<Note> notes)
    {
        ArgumentNullException.ThrowIfNull(notes);
        if (_writeProtected)
        {
            throw new InvalidOperationException(
                "Mevcut not dosyası okunamadığı için yazma koruması etkin; dosyanın üzerine yazılmadı.");
        }

        Directory.CreateDirectory(_directory);
        var document = new NotesDocument
        {
            SchemaVersion = NotesDocument.CurrentSchemaVersion,
            SavedAt = DateTime.Now,
            Notes = new List<Note?>(notes),
        };

        try
        {
            // Adım 1: Geçici dosyaya yaz ve işletim sistemi önbelleğini diske boşalt.
            using (var stream = new FileStream(TempPath, FileMode.Create, FileAccess.Write, FileShare.None,
                       bufferSize: 4096, FileOptions.WriteThrough))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
            {
                writer.Write(JsonSerializer.Serialize(document, JsonOptions));
                writer.Flush();
                stream.Flush(flushToDisk: true);
            }

            // Adım 2: Yazılanı geri oku ve doğrula.
            NotesDocument written = ReadDocument(TempPath);
            if ((written.Notes?.Count ?? 0) != notes.Count)
            {
                throw new InvalidDataException("Kayıt doğrulaması başarısız: yazılan not sayısı beklenenle uyuşmuyor.");
            }
        }
        catch
        {
            TryDelete(TempPath);
            throw;
        }

        // Adım 3: Atomik yer değiştirme. Eski dosya bir önceki nesil olarak .bak'ta kalır.
        ReplaceMainFile();
    }

    /// <inheritdoc />
    public string? CreateBackup(int keepLast)
    {
        if (!File.Exists(StoragePath))
        {
            return null;
        }

        Directory.CreateDirectory(BackupDirectory);
        string target = Path.Combine(BackupDirectory, $"notes_{DateTime.Now:yyyyMMdd_HHmmss}.json");
        File.Copy(StoragePath, target, overwrite: true);

        // Dosya adı zaman damgası içerdiği için ada göre sıralama = tarihe göre sıralama.
        IEnumerable<FileInfo> expired = new DirectoryInfo(BackupDirectory)
            .GetFiles("notes_*.json")
            .OrderByDescending(f => f.Name, StringComparer.Ordinal)
            .Skip(Math.Max(1, keepLast));
        foreach (FileInfo file in expired)
        {
            TryDelete(file.FullName);
        }

        return target;
    }

    private LoadResult RecoverFromCorruption(Exception cause)
    {
        string? quarantined = QuarantineCorruptedFile();
        if (quarantined is null)
        {
            // Bozuk dosya taşınamadıysa üzerine yazmayalım: kullanıcı elle kurtarmak isteyebilir.
            _writeProtected = true;
            return Empty(LoadStatus.StorageUnavailable,
                $"Not dosyası bozuk ve yedeklenemedi ({cause.Message}). Kayıt bu oturumda devre dışı.");
        }

        string message = $"Not dosyası okunamadı (bozuk JSON: {cause.Message}).\n\n" +
                         $"Bozuk dosya şuraya yedeklendi:\n{quarantined}";

        if (File.Exists(PreviousGenerationPath) && TryReadDocument(PreviousGenerationPath, out NotesDocument? previous))
        {
            return Build(previous, LoadStatus.RecoveredFromCorruption,
                message + "\n\nSon sağlam kayıt (notes.json.bak) bulundu ve yüklendi.", quarantined);
        }

        return Empty(LoadStatus.RecoveredFromCorruption, message + "\n\nTemiz bir not listesi ile başlatılıyor.",
            quarantined);
    }

    private string? QuarantineCorruptedFile()
    {
        try
        {
            string target = Path.Combine(_directory, $"notes_corrupted_{DateTime.Now:yyyyMMdd_HHmmss}.bak");
            File.Move(StoragePath, target, overwrite: true);
            return target;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private void ReplaceMainFile()
    {
        if (!File.Exists(StoragePath))
        {
            File.Move(TempPath, StoragePath);
            return;
        }

        try
        {
            // NTFS üzerinde atomik: ya tamamen eski ya tamamen yeni dosya görülür.
            File.Replace(TempPath, StoragePath, PreviousGenerationPath, ignoreMetadataErrors: true);
        }
        catch (Exception ex) when (ex is IOException or PlatformNotSupportedException)
        {
            // Bazı dosya sistemlerinde (ağ sürücüsü, FAT32) Replace desteklenmez: güvenli geri dönüş.
            File.Copy(StoragePath, PreviousGenerationPath, overwrite: true);
            File.Move(TempPath, StoragePath, overwrite: true);
        }
    }

    private void TryPromoteTempFile()
    {
        try
        {
            File.Move(TempPath, StoragePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Veriler bellekte; bir sonraki başarılı kayıt ana dosyayı zaten oluşturacak.
        }
    }

    private static NotesDocument ReadDocument(string path)
    {
        string json;
        using (var reader = new StreamReader(path, Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
        {
            json = reader.ReadToEnd();
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            throw new InvalidDataException("Dosya boş.");
        }

        return JsonSerializer.Deserialize<NotesDocument>(json, JsonOptions)
               ?? throw new InvalidDataException("JSON kök nesnesi boş (null).");
    }

    private static bool TryReadDocument(string path, out NotesDocument? document)
    {
        try
        {
            document = ReadDocument(path);
            return true;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidDataException
                                       or IOException or UnauthorizedAccessException)
        {
            document = null;
            return false;
        }
    }

    private static LoadResult Build(NotesDocument? document, LoadStatus status, string? message,
                                    string? backupPath = null)
    {
        // null öğeleri ayıkla ve aynı Id'ye sahip kopyaları tekilleştir.
        List<Note> notes = (document?.Notes ?? new List<Note?>())
            .OfType<Note>()
            .GroupBy(n => n.Id)
            .Select(g => g.First())
            .ToList();

        int integrityWarnings = 0;
        foreach (Note note in notes)
        {
            if (string.IsNullOrEmpty(note.ContentHash))
            {
                note.RefreshHash(); // Eski/elle yazılmış kayıt: özet yok, sessizce hesapla.
            }
            else if (!note.VerifyIntegrity())
            {
                integrityWarnings++;
                note.RefreshHash();
            }
        }

        if (integrityWarnings > 0)
        {
            string warning = $"{integrityWarnings} notun SHA-256 içerik özeti eşleşmedi. " +
                             "Dosya uygulama dışında değiştirilmiş olabilir; özetler yeniden hesaplandı.";
            message = message is null ? warning : message + "\n\n" + warning;
        }

        return new LoadResult(notes, status, message, backupPath, integrityWarnings);
    }

    private static LoadResult Empty(LoadStatus status, string? message = null, string? backupPath = null) =>
        new(Array.Empty<Note>(), status, message, backupPath);

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Temizlik başarısız olsa da ana işlem etkilenmemeli.
        }
    }
}
