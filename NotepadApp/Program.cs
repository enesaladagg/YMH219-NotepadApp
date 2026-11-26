using System.Text;
using YMH219.NotepadApp.Forms;
using YMH219.NotepadApp.Interfaces;
using YMH219.NotepadApp.Services;

namespace YMH219.NotepadApp;

/// <summary>Uygulamanın giriş noktası ve bileşim kökü (Composition Root).</summary>
internal static class Program
{
    private const string SingleInstanceMutexName = @"Local\YMH219-NotepadApp-SingleInstance";

    /// <summary>
    /// Uygulamayı başlatır: global hata yakalayıcıları kurar, tek örnek kontrolü yapar ve
    /// bağımlılıkları elle birbirine bağlar (Repository → NoteManager → MainForm).
    /// </summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ReportFatalError(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ReportFatalError(e.ExceptionObject as Exception);

        // İki örneğin aynı notes.json dosyasına aynı anda yazmasını engelle.
        using var mutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            MessageBox.Show("YMH219 Not Defteri zaten çalışıyor.", "Bilgi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        INoteRepository repository = new JsonNoteRepository(JsonNoteRepository.DefaultDirectory);
        var manager = new NoteManager(repository);
        var settingsStore = new SettingsStore(JsonNoteRepository.DefaultDirectory);
        using var spellChecker = new WindowsSpellChecker(settingsStore.Load().SpellLanguage);
        Application.Run(new MainForm(manager, settingsStore, spellChecker));
    }

    /// <summary>
    /// Beklenmeyen hataları <c>errors.log</c> dosyasına yazar ve kullanıcıyı bilgilendirir.
    /// Bu metot kendisi asla istisna fırlatmaz.
    /// </summary>
    private static void ReportFatalError(Exception? exception)
    {
        string logPath = Path.Combine(JsonNoteRepository.DefaultDirectory, "errors.log");
        try
        {
            Directory.CreateDirectory(JsonNoteRepository.DefaultDirectory);
            using var writer = new StreamWriter(logPath, append: true, Encoding.UTF8);
            writer.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {exception}");
            writer.WriteLine();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Log yazılamasa bile kullanıcıya mesaj gösterilecek.
        }

        MessageBox.Show(
            $"Beklenmeyen bir hata oluştu:\n\n{exception?.Message}\n\nAyrıntılar: {logPath}",
            "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
