namespace YMH219.NotepadApp.Models;

/// <summary>Depodan yükleme işleminin nasıl sonuçlandığını belirtir.</summary>
public enum LoadStatus
{
    /// <summary>Dosya sorunsuz okundu.</summary>
    Loaded,

    /// <summary>Henüz dosya yok; ilk kayıtta oluşturulacak.</summary>
    NewStore,

    /// <summary>Önceki oturum kayıt sırasında kesilmiş; notlar <c>.tmp</c> dosyasından kurtarıldı.</summary>
    RecoveredFromTemp,

    /// <summary>Dosya bozuktu; karantinaya alındı (yedeklendi) ve temiz/son sağlam liste başlatıldı.</summary>
    RecoveredFromCorruption,

    /// <summary>Dosyaya erişilemedi (izin/kilit). Veri kaybını önlemek için yazma koruması açıldı.</summary>
    StorageUnavailable,
}

/// <summary>
/// Depo yükleme sonucunu taşıyan değişmez nesne. Kullanıcı arayüzü bu bilgiye göre
/// uygun uyarıyı gösterir; depo katmanı hiçbir zaman <c>MessageBox</c> açmaz.
/// </summary>
/// <param name="Notes">Yüklenen notlar (hata durumunda boş).</param>
/// <param name="Status">Yükleme durumu.</param>
/// <param name="Message">Kullanıcıya gösterilecek açıklama (varsa).</param>
/// <param name="BackupPath">Bozuk dosyanın taşındığı yedek yolu (varsa).</param>
/// <param name="IntegrityWarnings">SHA-256 özeti eşleşmeyen not sayısı.</param>
public sealed record LoadResult(
    IReadOnlyList<Note> Notes,
    LoadStatus Status,
    string? Message = null,
    string? BackupPath = null,
    int IntegrityWarnings = 0);
