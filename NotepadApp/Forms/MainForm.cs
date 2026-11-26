using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Win32;
using YMH219.NotepadApp.Controls;
using YMH219.NotepadApp.Interfaces;
using YMH219.NotepadApp.Models;
using YMH219.NotepadApp.Services;
using YMH219.NotepadApp.Theming;

namespace YMH219.NotepadApp.Forms;

/// <summary>
/// Uygulamanın ana penceresi (Sunum katmanı).
/// </summary>
/// <remarks>
/// Form iş kuralı içermez: kullanıcı etkileşimlerini <see cref="NoteManager"/> çağrılarına
/// dönüştürür ve sonucu ekrana yansıtır. Görünüm ve etkileşim Windows 11 Not Defteri'ni
/// örnek alır: başlık çubuğuyla kaynaşan pencere, sistem teması/vurgu rengi, Ctrl+tekerlek
/// yakınlaştırma, satır/sütun gösteren durum çubuğu, hatırlanan pencere düzeni.
/// </remarks>
public partial class MainForm : Form
{
    private const string AllCategoriesLabel = "Tümü";
    private const float BaseContentFontSize = 11.25F;
    private const int ZoomStep = 10;

    private readonly NoteManager _manager;
    private readonly SettingsStore _settingsStore;
    private readonly ISpellCheckService _spell;
    private readonly AppSettings _settings;
    private readonly TransitionOverlay _themeOverlay = new();
    private readonly Dictionary<string, Bitmap> _iconCache = new();
    private readonly System.Windows.Forms.Timer _spellTimer = new() { Interval = 450 };
    private readonly ContextMenuStrip _contentMenu = new();
    private readonly ToolStripDropDown _themeDropDown = new();
    private readonly ThemeFlyout _themeFlyout = new();
    private readonly HoverMenuController _hoverMenus;

    private ThemePalette _palette = ThemePalette.Dark;
    private SaveVisual _saveVisual = SaveVisual.Idle;
    private Font? _contentFont;
    private Guid? _currentId;
    private bool _isLoadingEditor;
    private bool _hasPendingEdits;
    private bool _hasShownNote;

    private enum SaveVisual
    {
        Idle,
        Typing,
        Saved,
        Error,
    }

    /// <summary>Ana formu oluşturur.</summary>
    /// <param name="manager">İş mantığı servisi.</param>
    /// <param name="settingsStore">Görünüm ayarları deposu.</param>
    /// <param name="spell">Yazım denetimi servisi.</param>
    public MainForm(NoteManager manager, SettingsStore settingsStore, ISpellCheckService spell)
    {
        _manager = manager ?? throw new ArgumentNullException(nameof(manager));
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _spell = spell ?? throw new ArgumentNullException(nameof(spell));
        _settings = settingsStore.Load();

        InitializeComponent();
        Controls.Add(_themeOverlay);
        ApplyModernTypography();
        AnimationClock.SetUserPreference(_settings.Animations);

        BuildPaletteMenus();
        BuildThemeFlyout();
        BuildSpellingMenu();

        // Menüler: üzerine gelince açılır, yumuşakça belirir (alt menüler oluşturulduktan sonra bağlanır).
        _hoverMenus = new HoverMenuController(menuStrip, () => ActiveForm == this && !_themeDropDown.Visible);
        txtContent.ContextMenuStrip = _contentMenu;
        _contentMenu.Opening += contentMenu_Opening;
        _spellTimer.Tick += (_, _) =>
        {
            _spellTimer.Stop();
            RunSpellCheck();
        };

        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        Disposed += (_, _) =>
        {
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            _contentFont?.Dispose();
            ClearIconCache();
            _hoverMenus.Dispose();
            _spellTimer.Dispose();
            _contentMenu.Dispose();
            _themeDropDown.Dispose();
        };
    }

    private Note? CurrentNote => _currentId is Guid id ? _manager.Find(id) : null;

    // ───────────────────────────── Yaşam döngüsü ─────────────────────────────

    private void MainForm_Load(object? sender, EventArgs e)
    {
        RestoreWindowLayout();
        ApplyViewSettings();
        ApplyTheme(animated: false);

        LoadResult result = _manager.Load();
        ReportLoadResult(result);
        if (result.Status == LoadStatus.Loaded && _manager.Count > 0)
        {
            _manager.TryCreateBackup(out _);
        }

        PopulateCategoryFilter();
        RefreshNoteList(animate: true);
        if (noteList.Count > 0)
        {
            noteList.SelectIndex(0);
        }
        else
        {
            ShowEditor(null);
        }

        if (_manager.IsDirty)
        {
            SaveToDisk(userInitiated: false);
        }

        // Açılışta odak listede olsun; arama kutusu boşuna vurgulanmasın.
        ActiveControl = noteList;
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        CommitPendingEdits();
        if (_manager.IsDirty && !SaveToDisk(userInitiated: false))
        {
            DialogResult answer = MessageBox.Show(this,
                "Notlar kaydedilemedi. Yine de çıkmak istiyor musunuz?\n\nKaydedilmemiş değişiklikler kaybolacak.",
                "Kaydetme Hatası", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
        }

        SaveWindowLayout();
    }

    /// <summary>Not Defteri'ndeki gibi Ctrl+Tab ile notlar arasında gezinme ve Ctrl+Artı/Eksi/0 yakınlaştırma.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.Tab:
            case Keys.Control | Keys.PageDown:
                noteList.MoveSelection(1);
                return true;
            case Keys.Control | Keys.Shift | Keys.Tab:
            case Keys.Control | Keys.PageUp:
                noteList.MoveSelection(-1);
                return true;
            case Keys.Control | Keys.Oemplus:
            case Keys.Control | Keys.Add:
                ChangeZoom(ZoomStep);
                return true;
            case Keys.Control | Keys.OemMinus:
            case Keys.Control | Keys.Subtract:
                ChangeZoom(-ZoomStep);
                return true;
            case Keys.Control | Keys.D0:
            case Keys.Control | Keys.NumPad0:
                SetZoom(100);
                return true;
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    /// <inheritdoc />
    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        RenderToolbarIcons();
    }

    // ───────────────────────────── Liste ve filtreler ─────────────────────────────

    private void txtSearch_TextChanged(object? sender, EventArgs e) => ApplyFilters();

    private void chipCategories_SelectedIndexChanged(object? sender, EventArgs e) => ApplyFilters();

    /// <summary>Arama/kategori değişince liste kartları sırayla belirerek yenilenir.</summary>
    private void ApplyFilters()
    {
        if (CommitPendingEdits())
        {
            SaveToDisk(userInitiated: false);
        }

        RefreshNoteList(animate: true);
        if (_currentId is Guid id && !noteList.Contains(id))
        {
            ShowEditor(null, animate: true);
        }

        lblStatus.Text = string.IsNullOrWhiteSpace(txtSearch.Text) ? "Hazır" : $"{noteList.Count} sonuç bulundu";
    }

    private void noteList_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (noteList.SelectedNote is not Note selected || selected.Id == _currentId)
        {
            return;
        }

        bool previousChanged = CommitPendingEdits();
        int direction = e.OldIndex >= 0 ? Math.Sign(e.NewIndex - e.OldIndex) : 0;
        ShowEditor(selected, direction, animate: _hasShownNote);
        if (previousChanged)
        {
            SaveToDisk(userInitiated: false);
            RefreshNoteList();
        }
    }

    private void noteList_DeleteRequested(object? sender, EventArgs e) => DeleteCurrentNote();

    private void noteList_ItemActivated(object? sender, EventArgs e) => txtContent.Focus();

    /// <summary>Listeyi yeniler. <paramref name="animate"/> yalnızca filtre değişiminde kullanılır.</summary>
    private void RefreshNoteList(bool animate = false)
    {
        string? category = chipCategories.SelectedIndex > 0 ? chipCategories.SelectedItem : null;
        IReadOnlyList<Note> notes = _manager.Query(txtSearch.Text, category);
        noteList.EmptyText = _manager.Count == 0
            ? "Henüz not yok.\nİlk notunuzu oluşturmak için + düğmesine basın."
            : "Aramanızla eşleşen not bulunamadı.";
        noteList.SetItems(notes, _currentId, animate);

        lblNoteCount.Text = notes.Count == _manager.Count
            ? $"{_manager.Count} not"
            : $"{notes.Count} / {_manager.Count} not gösteriliyor";
    }

    private void PopulateCategoryFilter()
    {
        var items = new List<string> { AllCategoriesLabel };
        items.AddRange(_manager.GetCategories());
        chipCategories.SetItems(items, chipCategories.SelectedItem);
    }

    // ───────────────────────────── Editör ve otomatik kayıt ─────────────────────────────

    /// <summary>Notu editöre yükler; <paramref name="animate"/> ise içerik yön bilgisiyle kayarak belirir.</summary>
    /// <param name="note">Gösterilecek not; <c>null</c> ise boş durum ekranı.</param>
    /// <param name="direction">+1: listede aşağı gidildi, -1: yukarı gidildi, 0: yerinde.</param>
    /// <param name="animate">Geçiş animasyonu oynatılsın mı?</param>
    private void ShowEditor(Note? note, int direction = 0, bool animate = false)
    {
        autoSaveTimer.Stop();
        _hasPendingEdits = false;
        _isLoadingEditor = true;
        try
        {
            _currentId = note?.Id;
            tlpEditor.Visible = note is not null;
            emptyState.Visible = note is null;

            if (note is null)
            {
                lblStats.Text = string.Empty;
                lblCaret.Text = string.Empty;
            }
            else
            {
                _hasShownNote = true;
                txtCategory.AutoCompleteCustomSource.Clear();
                txtCategory.AutoCompleteCustomSource.AddRange(_manager.GetCategories().ToArray());

                txtTitle.Text = note.Title;
                txtCategory.Text = note.Category;
                txtTags.Text = string.Join(", ", note.Tags);
                txtContent.Text = note.Content;
                txtContent.SelectionStart = 0;
                txtContent.ScrollToCaret();

                UpdateDates(note);
                UpdateStats();
                UpdateCaretInfo();
            }
        }
        finally
        {
            _isLoadingEditor = false;
            UpdateCommandStates();
        }

        _spellTimer.Stop();
        RunSpellCheck();

        if (animate)
        {
            transitionOverlay.PlayEntrance(note is null ? emptyState : tlpEditor, _palette.Background, direction);
        }
    }

    private void Editor_TextChanged(object? sender, EventArgs e)
    {
        if (_isLoadingEditor || _currentId is null)
        {
            return;
        }

        _hasPendingEdits = true;
        autoSaveTimer.Stop();
        autoSaveTimer.Start();
        SetSaveState(SaveVisual.Typing, "● Kaydedilmedi");

        if (ReferenceEquals(sender, txtContent))
        {
            UpdateStats();
            UpdateCaretInfo();

            // Yazma durunca yeniden denetle (her tuşta değil).
            _spellTimer.Stop();
            _spellTimer.Start();
        }

        UpdateCommandStates();
    }

    private void txtContent_CaretMoved(object? sender, EventArgs e) => UpdateCaretInfo();

    /// <summary>Ctrl + fare tekerleği ile yakınlaştırma (Not Defteri davranışı).</summary>
    private void txtContent_MouseWheel(object? sender, MouseEventArgs e)
    {
        if ((ModifierKeys & Keys.Control) != Keys.Control)
        {
            return;
        }

        ChangeZoom(e.Delta > 0 ? ZoomStep : -ZoomStep);
        if (e is HandledMouseEventArgs handled)
        {
            handled.Handled = true;
        }
    }

    private void autoSaveTimer_Tick(object? sender, EventArgs e)
    {
        autoSaveTimer.Stop();
        if (CommitPendingEdits())
        {
            PopulateCategoryFilter();
            RefreshNoteList();
        }

        if (_manager.IsDirty)
        {
            SaveToDisk(userInitiated: false);
        }
        else
        {
            SetSaveState(SaveVisual.Saved, "Kaydedildi ✓");
        }

        UpdateCommandStates();
    }

    private bool CommitPendingEdits()
    {
        autoSaveTimer.Stop();
        if (!_hasPendingEdits || _currentId is not Guid id || _manager.Find(id) is null)
        {
            _hasPendingEdits = false;
            return false;
        }

        _hasPendingEdits = false;
        bool changed = _manager.Update(id, txtTitle.Text, txtContent.Text, txtCategory.Text,
            Note.ParseTags(txtTags.Text));
        if (changed && _manager.Find(id) is Note note)
        {
            UpdateDates(note);
        }

        return changed;
    }

    private bool SaveToDisk(bool userInitiated)
    {
        try
        {
            _manager.Save();
            SetSaveState(SaveVisual.Saved, $"Kaydedildi ✓  {DateTime.Now:HH:mm}");
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException
                                       or InvalidDataException or JsonException or NotSupportedException)
        {
            SetSaveState(SaveVisual.Error, "Kaydedilemedi ⚠");
            lblStatus.Text = ex.Message;
            if (userInitiated)
            {
                MessageBox.Show(this, $"Notlar kaydedilemedi:\n\n{ex.Message}", "Kaydetme Hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return false;
        }
    }

    // ───────────────────────────── Komutlar ─────────────────────────────

    private void mnuNew_Click(object? sender, EventArgs e)
    {
        if (CommitPendingEdits())
        {
            PopulateCategoryFilter();
        }

        string? category = chipCategories.SelectedIndex > 0 ? chipCategories.SelectedItem : null;
        Note note = _manager.Create(category);
        ShowEditor(note, direction: -1, animate: true);

        if (txtSearch.TextLength > 0)
        {
            txtSearch.Clear();
        }

        RefreshNoteList();
        SaveToDisk(userInitiated: false);
        lblStatus.Text = "Yeni not oluşturuldu";
        txtTitle.Focus();
        txtTitle.SelectAll();
    }

    private void mnuSave_Click(object? sender, EventArgs e)
    {
        if (CommitPendingEdits())
        {
            PopulateCategoryFilter();
            RefreshNoteList();
        }

        if (SaveToDisk(userInitiated: true))
        {
            lblStatus.Text = $"Tüm notlar kaydedildi → {_manager.StoragePath}";
        }
    }

    private void mnuDelete_Click(object? sender, EventArgs e) => DeleteCurrentNote();

    private void DeleteCurrentNote()
    {
        if (CurrentNote is not Note note)
        {
            return;
        }

        DialogResult answer = MessageBox.Show(this,
            $"\"{note.Title}\" notu kalıcı olarak silinsin mi?\n\nBu işlem geri alınamaz.",
            "Notu Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes)
        {
            return;
        }

        int previousIndex = noteList.SelectedIndex;
        autoSaveTimer.Stop();
        _hasPendingEdits = false;
        _manager.Delete(note.Id);
        _currentId = null;

        PopulateCategoryFilter();
        RefreshNoteList(); // Alttaki kartlar boşluğu kapatmak için yukarı kayar.
        if (noteList.Count > 0)
        {
            noteList.SelectIndex(Math.Clamp(previousIndex, 0, noteList.Count - 1));
        }
        else
        {
            ShowEditor(null, animate: true);
        }

        SaveToDisk(userInitiated: false);
        lblStatus.Text = $"\"{note.Title}\" silindi";
    }

    private void mnuPin_Click(object? sender, EventArgs e)
    {
        if (_currentId is not Guid id)
        {
            return;
        }

        CommitPendingEdits();
        bool pinned = _manager.TogglePin(id);
        RefreshNoteList(); // Kart, yeni yerine kayarak gider.
        SaveToDisk(userInitiated: false);
        UpdateCommandStates();
        lblStatus.Text = pinned ? "Not sabitlendi" : "Sabitleme kaldırıldı";
    }

    private void mnuRevert_Click(object? sender, EventArgs e)
    {
        if (_currentId is not Guid id)
        {
            return;
        }

        CommitPendingEdits();
        NoteMemento? restored = _manager.Revert(id);
        if (restored is null)
        {
            lblStatus.Text = "Bu oturumda dönülebilecek önceki sürüm yok.";
            return;
        }

        ShowEditor(_manager.Find(id), animate: true);
        PopulateCategoryFilter();
        RefreshNoteList();
        SaveToDisk(userInitiated: false);
        lblStatus.Text = $"{restored.VersionTimestamp:HH:mm:ss} sürümüne dönüldü (kalan geçmiş: {_manager.HistoryCount(id)})";
    }

    private void mnuExport_Click(object? sender, EventArgs e)
    {
        if (CommitPendingEdits())
        {
            SaveToDisk(userInitiated: false);
            RefreshNoteList();
        }

        if (CurrentNote is not Note note)
        {
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Notu TXT olarak dışa aktar",
            Filter = "Metin Belgesi (*.txt)|*.txt",
            DefaultExt = "txt",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = NoteExporter.SuggestFileName(note),
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            NoteExporter.ExportToTxt(note, dialog.FileName);
            lblStatus.Text = $"Dışa aktarıldı → {dialog.FileName}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException
                                       or ArgumentException)
        {
            MessageBox.Show(this, $"Dosya yazılamadı:\n\n{ex.Message}", "Dışa Aktarma Hatası",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void mnuBackup_Click(object? sender, EventArgs e)
    {
        CommitPendingEdits();
        if (_manager.IsDirty && !SaveToDisk(userInitiated: true))
        {
            return;
        }

        string? path = _manager.TryCreateBackup(out string? error);
        if (path is not null)
        {
            lblStatus.Text = $"Yedek oluşturuldu → {path}";
        }
        else
        {
            MessageBox.Show(this, error ?? "Yedeklenecek kayıtlı not dosyası henüz yok.", "Yedek Al",
                MessageBoxButtons.OK, error is null ? MessageBoxIcon.Information : MessageBoxIcon.Error);
        }
    }

    private void mnuOpenFolder_Click(object? sender, EventArgs e)
    {
        try
        {
            string path = _manager.StoragePath;
            string arguments = File.Exists(path) ? $"/select,\"{path}\"" : $"\"{Path.GetDirectoryName(path)}\"";
            Process.Start(new ProcessStartInfo("explorer.exe", arguments) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(this, ex.Message, "Klasör açılamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void mnuFind_Click(object? sender, EventArgs e)
    {
        txtSearch.Focus();
        txtSearch.SelectAll();
    }

    private void mnuNextNote_Click(object? sender, EventArgs e) => noteList.MoveSelection(1);

    private void mnuPrevNote_Click(object? sender, EventArgs e) => noteList.MoveSelection(-1);

    private void mnuThemeSystem_Click(object? sender, EventArgs e) => SetThemeMode(ThemeMode.System);

    private void mnuThemeLight_Click(object? sender, EventArgs e) => SetThemeMode(ThemeMode.Light);

    private void mnuThemeDark_Click(object? sender, EventArgs e) => SetThemeMode(ThemeMode.Dark);

    private void tsbTheme_Click(object? sender, EventArgs e) => ShowThemeFlyout();

    private void mnuPalette_Click(object? sender, EventArgs e) => ShowThemeFlyout();

    private void mnuZoomIn_Click(object? sender, EventArgs e) => ChangeZoom(ZoomStep);

    private void mnuZoomOut_Click(object? sender, EventArgs e) => ChangeZoom(-ZoomStep);

    private void mnuZoomReset_Click(object? sender, EventArgs e) => SetZoom(100);

    private void mnuStatusBar_Click(object? sender, EventArgs e)
    {
        _settings.ShowStatusBar = !_settings.ShowStatusBar;
        ApplyViewSettings();
        SaveSettings();
    }

    private void mnuWordWrap_Click(object? sender, EventArgs e)
    {
        _settings.WordWrap = !_settings.WordWrap;
        ApplyViewSettings();
        SaveSettings();
    }

    private void mnuAnimations_Click(object? sender, EventArgs e)
    {
        _settings.Animations = !_settings.Animations;
        AnimationClock.SetUserPreference(_settings.Animations);
        ApplyViewSettings();
        SaveSettings();
        lblStatus.Text = _settings.Animations ? "Animasyonlar açık" : "Animasyonlar kapalı";
    }

    private void mnuExit_Click(object? sender, EventArgs e) => Close();

    private void mnuAbout_Click(object? sender, EventArgs e)
    {
        MessageBox.Show(this,
            "YMH219 Not Defteri  v1.1\n\n" +
            "Nesne Tabanlı Programlama (YMH 219) dersi projesi.\n" +
            "Katmanlı mimari · Repository · Memento · Atomik JSON kaydı\n" +
            "Arayüz: Windows 11 Not Defteri'nden esinlenen Fluent tasarım\n\n" +
            $"Veri dosyası:\n{_manager.StoragePath}",
            "Hakkında", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    /// <summary>Sistem teması veya vurgu rengi değişince (Ayarlar uygulamasından) anında uyum sağlar.</summary>
    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is not (UserPreferenceCategory.General or UserPreferenceCategory.Color
            or UserPreferenceCategory.VisualStyle) || !IsHandleCreated || IsDisposed)
        {
            return;
        }

        BeginInvoke(() =>
        {
            if (!IsDisposed)
            {
                ApplyTheme(animated: true);
            }
        });
    }

    // ───────────────────────────── Yazım denetimi ─────────────────────────────

    /// <summary>Düzen › Yazım denetimi menüsüne sistemde yüklü sözlük dillerini ekler.</summary>
    private void BuildSpellingMenu()
    {
        foreach (string tag in _spell.SupportedLanguages)
        {
            var item = new ToolStripMenuItem(WindowsSpellChecker.DisplayName(tag)) { Tag = tag };
            item.Click += (_, _) =>
            {
                if (_spell.TrySetLanguage(tag))
                {
                    _settings.SpellLanguage = tag;
                    SaveSettings();
                    UpdateSpellingMenu();
                    RunSpellCheck();
                }
            };
            mnuSpelling.DropDownItems.Add(item);
        }

        if (_spell.SupportedLanguages.Count == 0)
        {
            mnuSpelling.DropDownItems.Add(new ToolStripMenuItem("Yüklü sözlük yok") { Enabled = false });
        }

        UpdateSpellingMenu();
    }

    private void UpdateSpellingMenu()
    {
        mnuSpellEnable.Checked = _settings.SpellCheck && _spell.IsAvailable;
        mnuSpellEnable.Enabled = _spell.IsAvailable;
        mnuSpellNext.Enabled = _spell.IsAvailable && _settings.SpellCheck;
        foreach (ToolStripItem item in mnuSpelling.DropDownItems)
        {
            if (item is ToolStripMenuItem { Tag: string tag } menuItem)
            {
                menuItem.Checked = tag == _spell.LanguageTag;
            }
        }
    }

    /// <summary>Notun içeriğini denetler; hatalı kelimelerin altı kırmızı dalgayla çizilir.</summary>
    private void RunSpellCheck()
    {
        if (!_settings.SpellCheck || !_spell.IsAvailable || _currentId is null)
        {
            txtContent.Issues = Array.Empty<SpellingIssue>();
            UpdateSpellingStatus();
            return;
        }

        txtContent.Issues = _spell.Check(txtContent.Text);
        UpdateSpellingStatus();
    }

    private void UpdateSpellingStatus()
    {
        if (!_spell.IsAvailable)
        {
            lblSpelling.Text = "Yazım denetimi yok";
            lblSpelling.ForeColor = _palette.TextMuted;
            return;
        }

        if (!_settings.SpellCheck || _currentId is null)
        {
            lblSpelling.Text = _settings.SpellCheck ? _spell.LanguageName : "Yazım denetimi kapalı";
            lblSpelling.ForeColor = _palette.TextMuted;
            return;
        }

        int count = txtContent.Issues.Count;
        lblSpelling.Text = count == 0 ? $"✓ {_spell.LanguageName}" : $"{count} yazım hatası";
        lblSpelling.ForeColor = count == 0 ? _palette.TextMuted : _palette.Danger;
    }

    private void mnuSpellEnable_Click(object? sender, EventArgs e)
    {
        _settings.SpellCheck = !_settings.SpellCheck;
        SaveSettings();
        UpdateSpellingMenu();
        RunSpellCheck();
    }

    /// <summary>F7: imleçten sonraki yazım hatasını seçer (Word'deki gibi).</summary>
    private void mnuSpellNext_Click(object? sender, EventArgs e)
    {
        if (_currentId is null || txtContent.NextIssue(txtContent.SelectionStart + txtContent.SelectionLength - 1) is not SpellingIssue issue)
        {
            lblStatus.Text = "Yazım hatası bulunamadı";
            return;
        }

        txtContent.Focus();
        txtContent.Select(issue.Start, issue.Length);
        txtContent.ScrollToCaret();
        IReadOnlyList<string> suggestions = _spell.Suggest(issue.Word, 3);
        lblStatus.Text = suggestions.Count > 0
            ? $"\"{issue.Word}\" → öneriler: {string.Join(", ", suggestions)}  (sağ tıklayarak düzeltin)"
            : $"\"{issue.Word}\" sözlükte bulunamadı";
    }

    /// <summary>Sağ tık menüsü: hatalı kelimenin üzerindeyse önce öneriler, sonra standart düzenleme komutları.</summary>
    private void contentMenu_Opening(object? sender, CancelEventArgs e)
    {
        _contentMenu.Items.Clear();
        Point client = txtContent.PointToClient(Cursor.Position);
        int index = txtContent.GetCharIndexFromPosition(client);
        SpellingIssue? issue = _settings.SpellCheck ? txtContent.IssueAt(index) : null;

        if (issue is not null)
        {
            using var bold = new Font(UiFonts.TextSemibold, 9.75F);
            if (issue.Action == SpellingAction.Delete)
            {
                var remove = new ToolStripMenuItem($"Tekrarlanan \"{issue.Word}\" kelimesini kaldır") { Font = new Font(bold, FontStyle.Regular) };
                remove.Click += (_, _) => ReplaceIssue(issue, string.Empty, removeLeadingSpace: true);
                _contentMenu.Items.Add(remove);
            }
            else
            {
                IReadOnlyList<string> suggestions = issue.Replacement is { Length: > 0 } r
                    ? new[] { r }
                    : _spell.Suggest(issue.Word, 5);
                if (suggestions.Count == 0)
                {
                    _contentMenu.Items.Add(new ToolStripMenuItem("Öneri bulunamadı") { Enabled = false });
                }

                foreach (string suggestion in suggestions)
                {
                    var item = new ToolStripMenuItem(suggestion) { Font = new Font(UiFonts.TextSemibold, 9.75F) };
                    item.Click += (_, _) => ReplaceIssue(issue, suggestion);
                    _contentMenu.Items.Add(item);
                }
            }

            _contentMenu.Items.Add(new ToolStripSeparator());
            var add = new ToolStripMenuItem($"\"{issue.Word}\" sözlüğe ekle");
            add.Click += (_, _) =>
            {
                _spell.AddToDictionary(issue.Word);
                RunSpellCheck();
            };
            var ignore = new ToolStripMenuItem("Tümünü yoksay");
            ignore.Click += (_, _) =>
            {
                _spell.Ignore(issue.Word);
                RunSpellCheck();
            };
            _contentMenu.Items.Add(add);
            _contentMenu.Items.Add(ignore);
            _contentMenu.Items.Add(new ToolStripSeparator());
        }

        AddEditCommand("Geri al", "Ctrl+Z", txtContent.CanUndo, () => txtContent.Undo());
        _contentMenu.Items.Add(new ToolStripSeparator());
        bool hasSelection = txtContent.SelectionLength > 0;
        AddEditCommand("Kes", "Ctrl+X", hasSelection, () => txtContent.Cut());
        AddEditCommand("Kopyala", "Ctrl+C", hasSelection, () => txtContent.Copy());
        AddEditCommand("Yapıştır", "Ctrl+V", Clipboard.ContainsText(), () => txtContent.Paste());
        AddEditCommand("Sil", "Del", hasSelection, () => txtContent.SelectedText = string.Empty);
        _contentMenu.Items.Add(new ToolStripSeparator());
        AddEditCommand("Tümünü seç", "Ctrl+A", txtContent.TextLength > 0, () => txtContent.SelectAll());

        ThemeManager.ApplyToToolStrip(_contentMenu, _palette);
        e.Cancel = false;
    }

    private void AddEditCommand(string text, string shortcut, bool enabled, Action action)
    {
        var item = new ToolStripMenuItem(text) { ShortcutKeyDisplayString = shortcut, Enabled = enabled };
        item.Click += (_, _) => action();
        _contentMenu.Items.Add(item);
    }

    /// <summary>Hatalı kelimeyi seçilen öneriyle değiştirir (Ctrl+Z ile geri alınabilir).</summary>
    private void ReplaceIssue(SpellingIssue issue, string replacement, bool removeLeadingSpace = false)
    {
        int start = issue.Start;
        int length = issue.Length;
        if (removeLeadingSpace && start > 0 && char.IsWhiteSpace(txtContent.Text[start - 1]))
        {
            start--;
            length++;
        }

        if (start + length > txtContent.TextLength)
        {
            return;
        }

        txtContent.Select(start, length);
        txtContent.SelectedText = replacement;
        txtContent.Focus();
        RunSpellCheck();
    }

    // ───────────────────────────── Renk paleti ─────────────────────────────

    /// <summary>Görünüm › Vurgu rengi ve Zemin tonu alt menülerini hazır paletlerden üretir.</summary>
    private void BuildPaletteMenus()
    {
        var system = new ToolStripMenuItem("Windows vurgu rengi") { Tag = PalettePresets.SystemAccentKey };
        system.Click += (_, _) => SetAccent(PalettePresets.SystemAccentKey);
        mnuAccent.DropDownItems.Add(system);
        mnuAccent.DropDownItems.Add(new ToolStripSeparator());
        foreach (AccentPreset preset in PalettePresets.Accents)
        {
            var item = new ToolStripMenuItem(preset.Name) { Tag = preset.Key };
            item.Click += (_, _) => SetAccent(preset.Key);
            mnuAccent.DropDownItems.Add(item);
        }

        foreach (TonePreset tone in PalettePresets.Tones)
        {
            var item = new ToolStripMenuItem(tone.Name) { Tag = tone.Key };
            item.Click += (_, _) => SetTone(tone.Key);
            mnuTone.DropDownItems.Add(item);
        }
    }

    /// <summary>Menüdeki renk noktalarını temaya göre yeniden çizer; seçili olanın etrafında halka vardır.</summary>
    private void UpdatePaletteMenus(bool dark)
    {
        int size = LogicalToDeviceUnits(16);
        foreach (ToolStripMenuItem item in mnuAccent.DropDownItems.OfType<ToolStripMenuItem>())
        {
            string key = (string)item.Tag!;
            Color color = PalettePresets.AccentColor(dark, key) ?? _palette.Accent;
            SetDotImage(item, color, color, key == _settings.AccentKey, size);
        }

        foreach (ToolStripMenuItem item in mnuTone.DropDownItems.OfType<ToolStripMenuItem>())
        {
            TonePreset tone = PalettePresets.Tones.First(t => t.Key == (string)item.Tag!);
            ThemePalette p = dark ? tone.Dark : tone.Light;
            SetDotImage(item, p.Background, p.Surface, tone.Key == _settings.ToneKey, size);
        }
    }

    private void SetDotImage(ToolStripMenuItem item, Color fill, Color inner, bool selected, int size)
    {
        Image? old = item.Image;
        var bitmap = new Bitmap(size, size);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            float pad = selected ? size * 0.22f : size * 0.12f;
            var dot = new RectangleF(pad, pad, size - (2 * pad) - 1, size - (2 * pad) - 1);
            using (var brush = new SolidBrush(fill))
            {
                g.FillEllipse(brush, dot);
            }

            if (inner != fill)
            {
                using var innerBrush = new SolidBrush(inner);
                g.FillPie(innerBrush, Rectangle.Round(dot), -45, 180);
            }

            using (var edge = new Pen(Gfx.Blend(fill, _palette.Text, 0.35)))
            {
                g.DrawEllipse(edge, dot);
            }

            if (selected)
            {
                using var ring = new Pen(_palette.Accent, Math.Max(1.5f, size / 10f));
                g.DrawEllipse(ring, 1, 1, size - 3, size - 3);
            }
        }

        item.Image = bitmap;
        item.Font = new Font(menuStrip.Font, selected ? FontStyle.Bold : FontStyle.Regular);
        old?.Dispose();
    }

    /// <summary>Kişiselleştir panelini hazırlar; değişiklikler anında (çapraz geçişle) uygulanır.</summary>
    private void BuildThemeFlyout()
    {
        var host = new ToolStripControlHost(_themeFlyout)
        {
            AutoSize = false,
            Size = _themeFlyout.Size,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        _themeDropDown.Items.Add(host);
        _themeDropDown.Padding = new Padding(1);
        DropDownAnimator.Attach(_themeDropDown);

        _themeFlyout.ModeSelected += (_, mode) => SetThemeMode(mode);
        _themeFlyout.AccentSelected += (_, key) => SetAccent(key);
        _themeFlyout.ToneSelected += (_, key) => SetTone(key);
    }

    private void ShowThemeFlyout()
    {
        Rectangle button = tsbTheme.Bounds;
        int x = Math.Max(0, button.Right - _themeFlyout.Width - 2);
        _themeDropDown.Show(menuStrip, new Point(x, button.Bottom + 2));
    }

    private void SetAccent(string key)
    {
        _settings.AccentKey = key;
        ApplyTheme(animated: true);
        SaveSettings();
        lblStatus.Text = "Vurgu rengi: " +
                         (PalettePresets.Accents.FirstOrDefault(a => a.Key == key)?.Name ?? "Windows vurgu rengi");
    }

    private void SetTone(string key)
    {
        _settings.ToneKey = key;
        ApplyTheme(animated: true);
        SaveSettings();
        lblStatus.Text = "Zemin tonu: " + (PalettePresets.Tones.FirstOrDefault(t => t.Key == key)?.Name ?? key);
    }

    // ───────────────────────────── Görünüm ─────────────────────────────

    private void SetThemeMode(ThemeMode mode)
    {
        _settings.Theme = mode;
        ApplyTheme(animated: true);
        SaveSettings();
        lblStatus.Text = $"{_palette.Name} tema etkin";
    }

    /// <summary>Temayı uygular; <paramref name="animated"/> ise eski görünüm yenisine çapraz geçişle dönüşür.</summary>
    private void ApplyTheme(bool animated)
    {
        bool dark = _settings.Theme switch
        {
            ThemeMode.Light => false,
            ThemeMode.Dark => true,
            _ => !SystemTheme.AppsUseLightTheme(),
        };

        Bitmap? before = animated ? TransitionOverlay.Snapshot(splitMain) : null;

        _palette = PalettePresets.Resolve(dark, _settings.ToneKey, _settings.AccentKey);
        ThemeManager.Apply(this, _palette);
        ThemeManager.ApplyToToolStrip(_contentMenu, _palette);
        ThemeManager.ApplyToToolStrip(_themeDropDown, _palette);
        ThemeManager.ApplyTree(_themeFlyout, _palette);
        _themeFlyout.Sync(_settings.Theme, _settings.AccentKey, _settings.ToneKey, dark, _palette);
        txtContent.SquiggleColor = _palette.Danger;
        txtContent.SecondarySquiggleColor = _palette.Accent;
        RenderToolbarIcons();
        UpdatePaletteMenus(dark);
        UpdateSpellingStatus();
        SetSaveState(_saveVisual, lblSaveState.Text ?? string.Empty);
        splitMain.Invalidate();

        mnuThemeSystem.Checked = _settings.Theme == ThemeMode.System;
        mnuThemeLight.Checked = _settings.Theme == ThemeMode.Light;
        mnuThemeDark.Checked = _settings.Theme == ThemeMode.Dark;

        if (before is not null)
        {
            splitMain.Update();
            _themeOverlay.PlayCrossfade(splitMain, before);
        }
    }

    private void ApplyViewSettings()
    {
        txtContent.WordWrap = _settings.WordWrap;
        txtContent.ScrollBars = _settings.WordWrap ? ScrollBars.Vertical : ScrollBars.Both;
        statusStrip.Visible = _settings.ShowStatusBar;
        mnuWordWrap.Checked = _settings.WordWrap;
        mnuStatusBar.Checked = _settings.ShowStatusBar;
        mnuAnimations.Checked = _settings.Animations;
        ApplyZoom();
    }

    private void ChangeZoom(int delta) => SetZoom(_settings.ZoomPercent + delta);

    private void SetZoom(int percent)
    {
        percent = Math.Clamp(percent, AppSettings.MinZoom, AppSettings.MaxZoom);
        if (percent == _settings.ZoomPercent)
        {
            return;
        }

        _settings.ZoomPercent = percent;
        ApplyZoom();
        SaveSettings();
    }

    private void ApplyZoom()
    {
        Font? old = _contentFont;
        _contentFont = new Font(UiFonts.Text, BaseContentFontSize * _settings.ZoomPercent / 100f);
        txtContent.Font = _contentFont;
        old?.Dispose();
        lblZoom.Text = $"%{_settings.ZoomPercent}";
    }

    /// <summary>Not Defteri'nde olduğu gibi Windows 11 yazı tipini (Segoe UI Variable) kullanır.</summary>
    private void ApplyModernTypography()
    {
        menuStrip.Font = new Font(UiFonts.Text, 9.75F);
        statusStrip.Font = new Font(UiFonts.Small, 8.75F);
        txtTitle.Font = new Font(UiFonts.DisplaySemibold, 20F);
        txtSearch.Font = new Font(UiFonts.Text, 10F);
        txtCategory.Font = new Font(UiFonts.Text, 9.75F);
        txtTags.Font = new Font(UiFonts.Text, 9.75F);
        lblDates.Font = new Font(UiFonts.Small, 8.5F);
        lblNoteCount.Font = new Font(UiFonts.Small, 8.5F);
    }

    /// <summary>Araç çubuğu ikonlarını geçerli tema rengi ve DPI ile Fluent ikon fontundan üretir.</summary>
    private void RenderToolbarIcons()
    {
        ClearIconCache();
        int size = LogicalToDeviceUnits(16);
        menuStrip.ImageScalingSize = new Size(size, size);
        tsbTheme.Image = GetIcon(FluentIcons.Theme);
        tsbExport.Image = GetIcon(FluentIcons.Export);
        tsbDelete.Image = GetIcon(FluentIcons.Delete);
        tsbRevert.Image = GetIcon(FluentIcons.Undo);
        UpdateCommandStates();
    }

    private Bitmap GetIcon(string glyph)
    {
        if (!_iconCache.TryGetValue(glyph, out Bitmap? bitmap))
        {
            bitmap = FluentIcons.Render(glyph, LogicalToDeviceUnits(16), _palette.Text);
            _iconCache[glyph] = bitmap;
        }

        return bitmap;
    }

    private void ClearIconCache()
    {
        foreach (Bitmap bitmap in _iconCache.Values)
        {
            bitmap.Dispose();
        }

        _iconCache.Clear();
    }

    /// <summary>Kenar çubuğu ayırıcısını tek piksellik ince bir çizgi olarak çizer (tutma alanı 5 piksel).</summary>
    private void splitMain_Paint(object? sender, PaintEventArgs e)
    {
        Rectangle r = splitMain.SplitterRectangle;
        using var background = new SolidBrush(_palette.Background);
        e.Graphics.FillRectangle(background, r);
        using var pen = new Pen(_palette.Border);
        int x = r.Left + (r.Width / 2);
        e.Graphics.DrawLine(pen, x, r.Top + 8, x, r.Bottom - 8);
    }

    // ───────────────────────────── Pencere düzeni ─────────────────────────────

    private void RestoreWindowLayout()
    {
        splitMain.Panel1MinSize = LogicalToDeviceUnits(250);
        splitMain.Panel2MinSize = LogicalToDeviceUnits(380);

        var bounds = new Rectangle(_settings.WindowX, _settings.WindowY, _settings.WindowWidth, _settings.WindowHeight);
        if (bounds.Width >= MinimumSize.Width && bounds.Height >= MinimumSize.Height &&
            Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(bounds)))
        {
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
        }

        if (_settings.WindowMaximized)
        {
            WindowState = FormWindowState.Maximized;
        }

        int max = Math.Max(splitMain.Panel1MinSize, splitMain.Width - splitMain.Panel2MinSize - splitMain.SplitterWidth);
        try
        {
            splitMain.SplitterDistance = Math.Clamp(LogicalToDeviceUnits(_settings.SplitterDistance), splitMain.Panel1MinSize, max);
        }
        catch (InvalidOperationException)
        {
            // Pencere çok darsa varsayılan genişlik kalır.
        }
    }

    private void SaveWindowLayout()
    {
        Rectangle bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        _settings.WindowX = bounds.X;
        _settings.WindowY = bounds.Y;
        _settings.WindowWidth = bounds.Width;
        _settings.WindowHeight = bounds.Height;
        _settings.WindowMaximized = WindowState == FormWindowState.Maximized;
        _settings.SplitterDistance = (int)Math.Round(splitMain.SplitterDistance * 96.0 / DeviceDpi);
        SaveSettings();
    }

    private void SaveSettings() => _settingsStore.TrySave(_settings);

    // ───────────────────────────── Yardımcılar ─────────────────────────────

    private void SetSaveState(SaveVisual visual, string text)
    {
        _saveVisual = visual;
        lblSaveState.Text = text;
        lblSaveState.ForeColor = visual switch
        {
            SaveVisual.Saved => _palette.Success,
            SaveVisual.Error => _palette.Danger,
            SaveVisual.Typing => _palette.Pin,
            _ => _palette.TextMuted,
        };
    }

    private void UpdateCommandStates()
    {
        Note? note = CurrentNote;
        bool hasNote = note is not null;
        int history = note is null ? 0 : _manager.HistoryCount(note.Id);
        bool canRevert = hasNote && (history > 0 || _hasPendingEdits);

        mnuDelete.Enabled = tsbDelete.Enabled = hasNote;
        mnuExport.Enabled = tsbExport.Enabled = hasNote;
        mnuPin.Enabled = tsbPin.Enabled = hasNote;
        mnuRevert.Enabled = tsbRevert.Enabled = canRevert;

        bool pinned = note?.IsPinned == true;
        mnuPin.Text = pinned ? "Sabitlemeyi kaldır" : "Sabitle";
        tsbPin.Image = GetIcon(pinned ? FluentIcons.Unpin : FluentIcons.Pin);
        tsbPin.ToolTipText = (pinned ? "Sabitlemeyi kaldır" : "Sabitle") + " (Ctrl+P)";
        tsbRevert.ToolTipText = history > 0
            ? $"Önceki sürüme dön — {history} sürüm (Ctrl+Shift+Z)"
            : "Önceki sürüme dön (Ctrl+Shift+Z)";
    }

    private void UpdateDates(Note note)
    {
        string hash = note.ContentHash.Length >= 10 ? note.ContentHash[..10] : note.ContentHash;
        lblDates.Text = $"Oluşturma {note.CreatedAt:dd.MM.yyyy HH:mm}   ·   " +
                        $"Son güncelleme {note.UpdatedAt:dd.MM.yyyy HH:mm:ss}   ·   SHA-256 {hash}…";
    }

    private void UpdateStats()
    {
        TextStatistics stats = TextAnalyzer.Analyze(txtContent.Text);
        lblStats.Text = $"{stats.Words:N0} kelime, {stats.Characters:N0} karakter  ·  " +
                        $"{TextAnalyzer.FormatReadingTime(stats.ReadingTime)} okuma";
    }

    /// <summary>Durum çubuğunda imleç konumu (Not Defteri'ndeki "Sat, Süt").</summary>
    private void UpdateCaretInfo()
    {
        if (_currentId is null)
        {
            lblCaret.Text = string.Empty;
            return;
        }

        string text = txtContent.Text;
        int position = Math.Clamp(txtContent.SelectionStart, 0, text.Length);
        ReadOnlySpan<char> before = text.AsSpan(0, position);
        int line = before.Count('\n') + 1;
        int column = position - (before.LastIndexOf('\n') + 1) + 1;
        int selected = txtContent.SelectionLength;
        lblCaret.Text = selected > 0
            ? $"Sat {line}, Süt {column}  ({selected:N0} seçili)"
            : $"Sat {line}, Süt {column}";
    }

    private void ReportLoadResult(LoadResult result)
    {
        switch (result.Status)
        {
            case LoadStatus.Loaded:
                lblStatus.Text = $"{result.Notes.Count} not yüklendi";
                if (result.IntegrityWarnings > 0)
                {
                    MessageBox.Show(this, result.Message, "Bütünlük Uyarısı",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                break;
            case LoadStatus.NewStore:
                lblStatus.Text = "Yeni not deposu oluşturulacak";
                break;
            case LoadStatus.RecoveredFromTemp:
                lblStatus.Text = "Notlar geçici dosyadan kurtarıldı";
                MessageBox.Show(this, result.Message, "Otomatik Kurtarma",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                break;
            case LoadStatus.RecoveredFromCorruption:
                lblStatus.Text = "Bozuk not dosyası yedeklendi";
                MessageBox.Show(this, result.Message, "Bozuk Dosya Kurtarıldı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                break;
            case LoadStatus.StorageUnavailable:
                lblStatus.Text = "Depolama erişilemez — kayıt devre dışı";
                SetSaveState(SaveVisual.Error, "Yazma koruması ⚠");
                MessageBox.Show(this, result.Message, "Depolama Hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                break;
        }
    }
}
