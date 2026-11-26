using System.Text;
using YMH219.NotepadApp.Models;

namespace YMH219.NotepadApp.Services;

/// <summary>Notları dış biçimlere aktaran yardımcı sınıf.</summary>
public static class NoteExporter
{
    private const int SeparatorWidth = 60;

    /// <summary>
    /// Notu başlık bilgileriyle birlikte UTF-8 (BOM'lu, Windows Not Defteri uyumlu) <c>.txt</c> dosyasına yazar.
    /// </summary>
    /// <param name="note">Dışa aktarılacak not.</param>
    /// <param name="filePath">Hedef dosya yolu.</param>
    public static void ExportToTxt(Note note, string filePath)
    {
        ArgumentNullException.ThrowIfNull(note);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        using var writer = new StreamWriter(filePath, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        writer.WriteLine(note.Title);
        writer.WriteLine(new string('=', Math.Clamp(note.Title.Length, 10, SeparatorWidth)));
        writer.WriteLine($"Kategori   : {note.Category}");
        if (note.Tags.Count > 0)
        {
            writer.WriteLine($"Etiketler  : {string.Join(", ", note.Tags.Select(t => "#" + t))}");
        }

        writer.WriteLine($"Oluşturma  : {note.CreatedAt:dd.MM.yyyy HH:mm}");
        writer.WriteLine($"Güncelleme : {note.UpdatedAt:dd.MM.yyyy HH:mm}");
        writer.WriteLine($"SHA-256    : {note.ContentHash}");
        writer.WriteLine(new string('-', SeparatorWidth));
        writer.WriteLine();
        writer.Write(note.Content);
    }

    /// <summary>Not başlığından Windows'ta geçerli bir dosya adı önerir.</summary>
    public static string SuggestFileName(Note note)
    {
        ArgumentNullException.ThrowIfNull(note);
        char[] invalid = Path.GetInvalidFileNameChars();
        string name = new string(note.Title.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim(' ', '.');
        if (name.Length == 0)
        {
            name = "not";
        }

        return (name.Length > 80 ? name[..80] : name) + ".txt";
    }
}
