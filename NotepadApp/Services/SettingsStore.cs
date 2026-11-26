using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using YMH219.NotepadApp.Models;

namespace YMH219.NotepadApp.Services;

/// <summary>
/// Görünüm tercihlerini <c>settings.json</c> dosyasında saklar.
/// </summary>
/// <remarks>
/// Ayarlar kritik veri olmadığından hata politikası nottan farklıdır: dosya bozuksa veya
/// okunamıyorsa sessizce varsayılanlara dönülür; kullanıcı uyarılarla rahatsız edilmez.
/// </remarks>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _directory;

    /// <summary>Yeni bir ayar deposu oluşturur.</summary>
    /// <param name="directory">Ayar dosyasının klasörü.</param>
    public SettingsStore(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = directory;
        FilePath = Path.Combine(directory, "settings.json");
    }

    /// <summary>Ayar dosyasının yolu.</summary>
    public string FilePath { get; }

    /// <summary>Ayarları yükler; sorun olursa varsayılanları döndürür.</summary>
    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return new AppSettings();
            }

            using var reader = new StreamReader(FilePath, Encoding.UTF8);
            AppSettings settings = JsonSerializer.Deserialize<AppSettings>(reader.ReadToEnd(), Options) ?? new AppSettings();
            settings.Normalize();
            return settings;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return new AppSettings();
        }
    }

    /// <summary>Ayarları kaydetmeyi dener (önce .tmp, sonra yer değiştirme).</summary>
    /// <returns>Başarılıysa <c>true</c>.</returns>
    public bool TrySave(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        string temp = FilePath + ".tmp";
        try
        {
            Directory.CreateDirectory(_directory);
            using (var writer = new StreamWriter(temp, append: false, new UTF8Encoding(false)))
            {
                writer.Write(JsonSerializer.Serialize(settings, Options));
            }

            File.Move(temp, FilePath, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }
}
