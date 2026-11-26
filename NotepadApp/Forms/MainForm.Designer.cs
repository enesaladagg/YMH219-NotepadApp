#nullable disable

namespace YMH219.NotepadApp.Forms
{
    partial class MainForm
    {
        /// <summary>Tasarımcı tarafından kullanılan bileşen kapsayıcısı.</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>Kullanılan kaynakları serbest bırakır.</summary>
        /// <param name="disposing">Yönetilen kaynaklar serbest bırakılacaksa <c>true</c>.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Tasarımcı desteği için gerekli metot. İçeriği kod düzenleyicisiyle değiştirmeyin.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            menuStrip = new MenuStrip();
            mnuFile = new ToolStripMenuItem();
            mnuNew = new ToolStripMenuItem();
            mnuSave = new ToolStripMenuItem();
            mnuExport = new ToolStripMenuItem();
            mnuFileSep1 = new ToolStripSeparator();
            mnuBackup = new ToolStripMenuItem();
            mnuOpenFolder = new ToolStripMenuItem();
            mnuFileSep2 = new ToolStripSeparator();
            mnuExit = new ToolStripMenuItem();
            mnuEdit = new ToolStripMenuItem();
            mnuFind = new ToolStripMenuItem();
            mnuEditSep1 = new ToolStripSeparator();
            mnuNextNote = new ToolStripMenuItem();
            mnuPrevNote = new ToolStripMenuItem();
            mnuEditSep2 = new ToolStripSeparator();
            mnuRevert = new ToolStripMenuItem();
            mnuPin = new ToolStripMenuItem();
            mnuEditSep3 = new ToolStripSeparator();
            mnuDelete = new ToolStripMenuItem();
            mnuEditSep4 = new ToolStripSeparator();
            mnuSpelling = new ToolStripMenuItem();
            mnuSpellEnable = new ToolStripMenuItem();
            mnuSpellNext = new ToolStripMenuItem();
            mnuSpellSep = new ToolStripSeparator();
            mnuView = new ToolStripMenuItem();
            mnuTheme = new ToolStripMenuItem();
            mnuThemeSystem = new ToolStripMenuItem();
            mnuThemeLight = new ToolStripMenuItem();
            mnuThemeDark = new ToolStripMenuItem();
            mnuAccent = new ToolStripMenuItem();
            mnuTone = new ToolStripMenuItem();
            mnuPalette = new ToolStripMenuItem();
            mnuViewSep1 = new ToolStripSeparator();
            mnuZoom = new ToolStripMenuItem();
            mnuZoomIn = new ToolStripMenuItem();
            mnuZoomOut = new ToolStripMenuItem();
            mnuZoomReset = new ToolStripMenuItem();
            mnuStatusBar = new ToolStripMenuItem();
            mnuWordWrap = new ToolStripMenuItem();
            mnuViewSep2 = new ToolStripSeparator();
            mnuAnimations = new ToolStripMenuItem();
            mnuHelp = new ToolStripMenuItem();
            mnuAbout = new ToolStripMenuItem();
            tsbTheme = new ToolStripButton();
            tsbExport = new ToolStripButton();
            tsSep1 = new ToolStripSeparator();
            tsbDelete = new ToolStripButton();
            tsbRevert = new ToolStripButton();
            tsbPin = new ToolStripButton();
            statusStrip = new StatusStrip();
            lblStatus = new ToolStripStatusLabel();
            lblCaret = new ToolStripStatusLabel();
            lblStats = new ToolStripStatusLabel();
            lblSpelling = new ToolStripStatusLabel();
            lblZoom = new ToolStripStatusLabel();
            lblEncoding = new ToolStripStatusLabel();
            lblSaveState = new ToolStripStatusLabel();
            splitMain = new SplitContainer();
            tlpLeft = new TableLayoutPanel();
            tlpSidebarHeader = new TableLayoutPanel();
            pnlSearch = new Controls.RoundedPanel();
            txtSearch = new TextBox();
            btnNew = new Controls.ModernButton();
            chipCategories = new Controls.ChipBar();
            noteList = new Controls.NoteListView();
            lblNoteCount = new Label();
            transitionOverlay = new Controls.TransitionOverlay();
            tlpEditor = new TableLayoutPanel();
            txtTitle = new TextBox();
            tlpMeta = new TableLayoutPanel();
            pnlCategory = new Controls.RoundedPanel();
            txtCategory = new TextBox();
            pnlTags = new Controls.RoundedPanel();
            txtTags = new TextBox();
            pnlContent = new Controls.RoundedPanel();
            txtContent = new Controls.SpellCheckTextBox();
            lblDates = new Label();
            emptyState = new Controls.EmptyStateView();
            autoSaveTimer = new System.Windows.Forms.Timer(components);
            toolTip = new ToolTip(components);
            menuStrip.SuspendLayout();
            statusStrip.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitMain).BeginInit();
            splitMain.Panel1.SuspendLayout();
            splitMain.Panel2.SuspendLayout();
            splitMain.SuspendLayout();
            tlpLeft.SuspendLayout();
            tlpSidebarHeader.SuspendLayout();
            pnlSearch.SuspendLayout();
            tlpEditor.SuspendLayout();
            tlpMeta.SuspendLayout();
            pnlCategory.SuspendLayout();
            pnlTags.SuspendLayout();
            pnlContent.SuspendLayout();
            SuspendLayout();
            //
            // menuStrip
            //
            menuStrip.ImageScalingSize = new Size(16, 16);
            menuStrip.Items.AddRange(new ToolStripItem[] { mnuFile, mnuEdit, mnuView, mnuHelp, tsbTheme, tsbExport, tsSep1, tsbDelete, tsbRevert, tsbPin });
            menuStrip.Location = new Point(0, 0);
            menuStrip.Name = "menuStrip";
            menuStrip.Padding = new Padding(8, 4, 8, 4);
            menuStrip.ShowItemToolTips = true;
            menuStrip.Size = new Size(1100, 34);
            menuStrip.TabIndex = 0;
            //
            // mnuFile
            //
            mnuFile.DropDownItems.AddRange(new ToolStripItem[] { mnuNew, mnuSave, mnuExport, mnuFileSep1, mnuBackup, mnuOpenFolder, mnuFileSep2, mnuExit });
            mnuFile.Name = "mnuFile";
            mnuFile.Padding = new Padding(8, 0, 8, 0);
            mnuFile.Text = "&Dosya";
            //
            // mnuNew
            //
            mnuNew.Name = "mnuNew";
            mnuNew.ShortcutKeys = Keys.Control | Keys.N;
            mnuNew.Text = "Yeni not";
            mnuNew.Click += mnuNew_Click;
            //
            // mnuSave
            //
            mnuSave.Name = "mnuSave";
            mnuSave.ShortcutKeys = Keys.Control | Keys.S;
            mnuSave.Text = "Şimdi kaydet";
            mnuSave.Click += mnuSave_Click;
            //
            // mnuExport
            //
            mnuExport.Name = "mnuExport";
            mnuExport.ShortcutKeys = Keys.Control | Keys.E;
            mnuExport.Text = "TXT olarak dışa aktar…";
            mnuExport.Click += mnuExport_Click;
            //
            // mnuFileSep1
            //
            mnuFileSep1.Name = "mnuFileSep1";
            //
            // mnuBackup
            //
            mnuBackup.Name = "mnuBackup";
            mnuBackup.Text = "Yedek al";
            mnuBackup.Click += mnuBackup_Click;
            //
            // mnuOpenFolder
            //
            mnuOpenFolder.Name = "mnuOpenFolder";
            mnuOpenFolder.Text = "Veri klasörünü aç";
            mnuOpenFolder.Click += mnuOpenFolder_Click;
            //
            // mnuFileSep2
            //
            mnuFileSep2.Name = "mnuFileSep2";
            //
            // mnuExit
            //
            mnuExit.Name = "mnuExit";
            mnuExit.ShortcutKeyDisplayString = "Alt+F4";
            mnuExit.Text = "Çıkış";
            mnuExit.Click += mnuExit_Click;
            //
            // mnuEdit
            //
            mnuEdit.DropDownItems.AddRange(new ToolStripItem[] { mnuFind, mnuEditSep1, mnuNextNote, mnuPrevNote, mnuEditSep2, mnuRevert, mnuPin, mnuEditSep3, mnuDelete, mnuEditSep4, mnuSpelling });
            mnuEdit.Name = "mnuEdit";
            mnuEdit.Padding = new Padding(8, 0, 8, 0);
            mnuEdit.Text = "Dü&zen";
            //
            // mnuFind
            //
            mnuFind.Name = "mnuFind";
            mnuFind.ShortcutKeys = Keys.Control | Keys.F;
            mnuFind.Text = "Notlarda ara";
            mnuFind.Click += mnuFind_Click;
            //
            // mnuEditSep1
            //
            mnuEditSep1.Name = "mnuEditSep1";
            //
            // mnuNextNote
            //
            mnuNextNote.Name = "mnuNextNote";
            mnuNextNote.ShortcutKeyDisplayString = "Ctrl+Tab";
            mnuNextNote.Text = "Sonraki not";
            mnuNextNote.Click += mnuNextNote_Click;
            //
            // mnuPrevNote
            //
            mnuPrevNote.Name = "mnuPrevNote";
            mnuPrevNote.ShortcutKeyDisplayString = "Ctrl+Shift+Tab";
            mnuPrevNote.Text = "Önceki not";
            mnuPrevNote.Click += mnuPrevNote_Click;
            //
            // mnuEditSep2
            //
            mnuEditSep2.Name = "mnuEditSep2";
            //
            // mnuRevert
            //
            mnuRevert.Name = "mnuRevert";
            mnuRevert.ShortcutKeys = Keys.Control | Keys.Shift | Keys.Z;
            mnuRevert.Text = "Önceki sürüme dön";
            mnuRevert.Click += mnuRevert_Click;
            //
            // mnuPin
            //
            mnuPin.Name = "mnuPin";
            mnuPin.ShortcutKeys = Keys.Control | Keys.P;
            mnuPin.Text = "Sabitle";
            mnuPin.Click += mnuPin_Click;
            //
            // mnuEditSep3
            //
            mnuEditSep3.Name = "mnuEditSep3";
            //
            // mnuDelete
            //
            mnuDelete.Name = "mnuDelete";
            mnuDelete.ShortcutKeys = Keys.Control | Keys.Delete;
            mnuDelete.Text = "Notu sil";
            mnuDelete.Click += mnuDelete_Click;
            //
            // mnuEditSep4
            //
            mnuEditSep4.Name = "mnuEditSep4";
            //
            // mnuSpelling
            //
            mnuSpelling.DropDownItems.AddRange(new ToolStripItem[] { mnuSpellEnable, mnuSpellNext, mnuSpellSep });
            mnuSpelling.Name = "mnuSpelling";
            mnuSpelling.Text = "Yazım denetimi";
            //
            // mnuSpellEnable
            //
            mnuSpellEnable.Name = "mnuSpellEnable";
            mnuSpellEnable.Text = "Yazım hatalarını göster";
            mnuSpellEnable.Click += mnuSpellEnable_Click;
            //
            // mnuSpellNext
            //
            mnuSpellNext.Name = "mnuSpellNext";
            mnuSpellNext.ShortcutKeys = Keys.F7;
            mnuSpellNext.Text = "Sonraki yazım hatası";
            mnuSpellNext.Click += mnuSpellNext_Click;
            //
            // mnuSpellSep
            //
            mnuSpellSep.Name = "mnuSpellSep";
            //
            // mnuView
            //
            mnuView.DropDownItems.AddRange(new ToolStripItem[] { mnuTheme, mnuAccent, mnuTone, mnuPalette, mnuViewSep1, mnuZoom, mnuStatusBar, mnuWordWrap, mnuViewSep2, mnuAnimations });
            mnuView.Name = "mnuView";
            mnuView.Padding = new Padding(8, 0, 8, 0);
            mnuView.Text = "&Görünüm";
            //
            // mnuTheme
            //
            mnuTheme.DropDownItems.AddRange(new ToolStripItem[] { mnuThemeSystem, mnuThemeLight, mnuThemeDark });
            mnuTheme.Name = "mnuTheme";
            mnuTheme.Text = "Tema";
            //
            // mnuThemeSystem
            //
            mnuThemeSystem.Name = "mnuThemeSystem";
            mnuThemeSystem.Text = "Sistem ayarını kullan";
            mnuThemeSystem.Click += mnuThemeSystem_Click;
            //
            // mnuThemeLight
            //
            mnuThemeLight.Name = "mnuThemeLight";
            mnuThemeLight.Text = "Açık";
            mnuThemeLight.Click += mnuThemeLight_Click;
            //
            // mnuThemeDark
            //
            mnuThemeDark.Name = "mnuThemeDark";
            mnuThemeDark.Text = "Koyu";
            mnuThemeDark.Click += mnuThemeDark_Click;
            //
            // mnuAccent
            //
            mnuAccent.Name = "mnuAccent";
            mnuAccent.Text = "Vurgu rengi";
            //
            // mnuTone
            //
            mnuTone.Name = "mnuTone";
            mnuTone.Text = "Zemin tonu";
            //
            // mnuPalette
            //
            mnuPalette.Name = "mnuPalette";
            mnuPalette.Text = "Renk paleti…";
            mnuPalette.Click += mnuPalette_Click;
            //
            // mnuViewSep1
            //
            mnuViewSep1.Name = "mnuViewSep1";
            //
            // mnuZoom
            //
            mnuZoom.DropDownItems.AddRange(new ToolStripItem[] { mnuZoomIn, mnuZoomOut, mnuZoomReset });
            mnuZoom.Name = "mnuZoom";
            mnuZoom.Text = "Yakınlaştır";
            //
            // mnuZoomIn
            //
            mnuZoomIn.Name = "mnuZoomIn";
            mnuZoomIn.ShortcutKeyDisplayString = "Ctrl+Artı";
            mnuZoomIn.Text = "Yakınlaştır";
            mnuZoomIn.Click += mnuZoomIn_Click;
            //
            // mnuZoomOut
            //
            mnuZoomOut.Name = "mnuZoomOut";
            mnuZoomOut.ShortcutKeyDisplayString = "Ctrl+Eksi";
            mnuZoomOut.Text = "Uzaklaştır";
            mnuZoomOut.Click += mnuZoomOut_Click;
            //
            // mnuZoomReset
            //
            mnuZoomReset.Name = "mnuZoomReset";
            mnuZoomReset.ShortcutKeyDisplayString = "Ctrl+0";
            mnuZoomReset.Text = "Varsayılan yakınlaştırmayı geri yükle";
            mnuZoomReset.Click += mnuZoomReset_Click;
            //
            // mnuStatusBar
            //
            mnuStatusBar.Name = "mnuStatusBar";
            mnuStatusBar.Text = "Durum çubuğu";
            mnuStatusBar.Click += mnuStatusBar_Click;
            //
            // mnuWordWrap
            //
            mnuWordWrap.Name = "mnuWordWrap";
            mnuWordWrap.Text = "Sözcük kaydırma";
            mnuWordWrap.Click += mnuWordWrap_Click;
            //
            // mnuViewSep2
            //
            mnuViewSep2.Name = "mnuViewSep2";
            //
            // mnuAnimations
            //
            mnuAnimations.Name = "mnuAnimations";
            mnuAnimations.Text = "Animasyonlar";
            mnuAnimations.Click += mnuAnimations_Click;
            //
            // mnuHelp
            //
            mnuHelp.DropDownItems.AddRange(new ToolStripItem[] { mnuAbout });
            mnuHelp.Name = "mnuHelp";
            mnuHelp.Padding = new Padding(8, 0, 8, 0);
            mnuHelp.Text = "&Yardım";
            //
            // mnuAbout
            //
            mnuAbout.Name = "mnuAbout";
            mnuAbout.Text = "Hakkında";
            mnuAbout.Click += mnuAbout_Click;
            //
            // tsbTheme
            //
            tsbTheme.Alignment = ToolStripItemAlignment.Right;
            tsbTheme.AutoToolTip = false;
            tsbTheme.DisplayStyle = ToolStripItemDisplayStyle.Image;
            tsbTheme.Margin = new Padding(2, 0, 0, 0);
            tsbTheme.Name = "tsbTheme";
            tsbTheme.Padding = new Padding(6, 4, 6, 4);
            tsbTheme.ToolTipText = "Koyu / açık tema";
            tsbTheme.Click += tsbTheme_Click;
            //
            // tsbExport
            //
            tsbExport.Alignment = ToolStripItemAlignment.Right;
            tsbExport.AutoToolTip = false;
            tsbExport.DisplayStyle = ToolStripItemDisplayStyle.Image;
            tsbExport.Margin = new Padding(2, 0, 2, 0);
            tsbExport.Name = "tsbExport";
            tsbExport.Padding = new Padding(6, 4, 6, 4);
            tsbExport.ToolTipText = "TXT olarak dışa aktar (Ctrl+E)";
            tsbExport.Click += mnuExport_Click;
            //
            // tsSep1
            //
            tsSep1.Alignment = ToolStripItemAlignment.Right;
            tsSep1.Name = "tsSep1";
            //
            // tsbDelete
            //
            tsbDelete.Alignment = ToolStripItemAlignment.Right;
            tsbDelete.AutoToolTip = false;
            tsbDelete.DisplayStyle = ToolStripItemDisplayStyle.Image;
            tsbDelete.Margin = new Padding(2, 0, 2, 0);
            tsbDelete.Name = "tsbDelete";
            tsbDelete.Padding = new Padding(6, 4, 6, 4);
            tsbDelete.ToolTipText = "Notu sil (Ctrl+Delete)";
            tsbDelete.Click += mnuDelete_Click;
            //
            // tsbRevert
            //
            tsbRevert.Alignment = ToolStripItemAlignment.Right;
            tsbRevert.AutoToolTip = false;
            tsbRevert.DisplayStyle = ToolStripItemDisplayStyle.Image;
            tsbRevert.Margin = new Padding(2, 0, 2, 0);
            tsbRevert.Name = "tsbRevert";
            tsbRevert.Padding = new Padding(6, 4, 6, 4);
            tsbRevert.ToolTipText = "Önceki sürüme dön (Ctrl+Shift+Z)";
            tsbRevert.Click += mnuRevert_Click;
            //
            // tsbPin
            //
            tsbPin.Alignment = ToolStripItemAlignment.Right;
            tsbPin.AutoToolTip = false;
            tsbPin.DisplayStyle = ToolStripItemDisplayStyle.Image;
            tsbPin.Margin = new Padding(2, 0, 2, 0);
            tsbPin.Name = "tsbPin";
            tsbPin.Padding = new Padding(6, 4, 6, 4);
            tsbPin.ToolTipText = "Sabitle (Ctrl+P)";
            tsbPin.Click += mnuPin_Click;
            //
            // statusStrip
            //
            statusStrip.Items.AddRange(new ToolStripItem[] { lblStatus, lblCaret, lblStats, lblSpelling, lblZoom, lblEncoding, lblSaveState });
            statusStrip.Location = new Point(0, 674);
            statusStrip.Name = "statusStrip";
            statusStrip.Padding = new Padding(12, 2, 12, 2);
            statusStrip.ShowItemToolTips = true;
            statusStrip.SizingGrip = false;
            statusStrip.Size = new Size(1100, 26);
            statusStrip.TabIndex = 2;
            //
            // lblStatus
            //
            lblStatus.Name = "lblStatus";
            lblStatus.Spring = true;
            lblStatus.Text = "Hazır";
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            //
            // lblCaret
            //
            lblCaret.BorderSides = ToolStripStatusLabelBorderSides.Left;
            lblCaret.Name = "lblCaret";
            lblCaret.Padding = new Padding(10, 0, 10, 0);
            //
            // lblStats
            //
            lblStats.BorderSides = ToolStripStatusLabelBorderSides.Left;
            lblStats.Name = "lblStats";
            lblStats.Padding = new Padding(10, 0, 10, 0);
            //
            // lblSpelling
            //
            lblSpelling.BorderSides = ToolStripStatusLabelBorderSides.Left;
            lblSpelling.Name = "lblSpelling";
            lblSpelling.Padding = new Padding(10, 0, 10, 0);
            lblSpelling.ToolTipText = "Sonraki yazım hatasına git (F7)";
            lblSpelling.Click += mnuSpellNext_Click;
            //
            // lblZoom
            //
            lblZoom.BorderSides = ToolStripStatusLabelBorderSides.Left;
            lblZoom.Name = "lblZoom";
            lblZoom.Padding = new Padding(10, 0, 10, 0);
            lblZoom.Text = "%100";
            //
            // lblEncoding
            //
            lblEncoding.BorderSides = ToolStripStatusLabelBorderSides.Left;
            lblEncoding.Name = "lblEncoding";
            lblEncoding.Padding = new Padding(10, 0, 10, 0);
            lblEncoding.Text = "UTF-8";
            //
            // lblSaveState
            //
            lblSaveState.BorderSides = ToolStripStatusLabelBorderSides.Left;
            lblSaveState.Name = "lblSaveState";
            lblSaveState.Padding = new Padding(10, 0, 0, 0);
            lblSaveState.Text = "—";
            //
            // splitMain
            //
            splitMain.Dock = DockStyle.Fill;
            splitMain.FixedPanel = FixedPanel.Panel1;
            splitMain.Location = new Point(0, 34);
            splitMain.Name = "splitMain";
            //
            // splitMain.Panel1
            //
            splitMain.Panel1.Controls.Add(tlpLeft);
            //
            // splitMain.Panel2
            //
            splitMain.Panel2.Controls.Add(transitionOverlay);
            splitMain.Panel2.Controls.Add(tlpEditor);
            splitMain.Panel2.Controls.Add(emptyState);
            splitMain.Size = new Size(1100, 640);
            splitMain.SplitterDistance = 330;
            splitMain.SplitterWidth = 5;
            splitMain.TabIndex = 1;
            splitMain.Paint += splitMain_Paint;
            //
            // tlpLeft
            //
            tlpLeft.ColumnCount = 1;
            tlpLeft.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpLeft.Controls.Add(tlpSidebarHeader, 0, 0);
            tlpLeft.Controls.Add(chipCategories, 0, 1);
            tlpLeft.Controls.Add(noteList, 0, 2);
            tlpLeft.Controls.Add(lblNoteCount, 0, 3);
            tlpLeft.Dock = DockStyle.Fill;
            tlpLeft.Location = new Point(0, 0);
            tlpLeft.Name = "tlpLeft";
            tlpLeft.Padding = new Padding(10, 8, 4, 2);
            tlpLeft.RowCount = 4;
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            tlpLeft.Size = new Size(330, 640);
            tlpLeft.TabIndex = 0;
            //
            // tlpSidebarHeader
            //
            tlpSidebarHeader.ColumnCount = 2;
            tlpSidebarHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpSidebarHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 46F));
            tlpSidebarHeader.Controls.Add(pnlSearch, 0, 0);
            tlpSidebarHeader.Controls.Add(btnNew, 1, 0);
            tlpSidebarHeader.Dock = DockStyle.Fill;
            tlpSidebarHeader.Margin = new Padding(0);
            tlpSidebarHeader.Name = "tlpSidebarHeader";
            tlpSidebarHeader.RowCount = 1;
            tlpSidebarHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpSidebarHeader.TabIndex = 0;
            //
            // pnlSearch
            //
            pnlSearch.Controls.Add(txtSearch);
            pnlSearch.Cursor = Cursors.IBeam;
            pnlSearch.Dock = DockStyle.Fill;
            pnlSearch.Glyph = "";
            pnlSearch.Margin = new Padding(4, 4, 6, 4);
            pnlSearch.Name = "pnlSearch";
            pnlSearch.Padding = new Padding(34, 9, 10, 4);
            pnlSearch.TabIndex = 0;
            //
            // txtSearch
            //
            txtSearch.BorderStyle = BorderStyle.None;
            txtSearch.Dock = DockStyle.Fill;
            txtSearch.Font = new Font("Segoe UI", 10F);
            txtSearch.Name = "txtSearch";
            txtSearch.PlaceholderText = "Ara: başlık, içerik veya #etiket";
            txtSearch.TabIndex = 0;
            txtSearch.TextChanged += txtSearch_TextChanged;
            //
            // btnNew
            //
            btnNew.Dock = DockStyle.Fill;
            btnNew.Margin = new Padding(0, 4, 4, 4);
            btnNew.Name = "btnNew";
            btnNew.TabIndex = 1;
            btnNew.Click += mnuNew_Click;
            //
            // chipCategories
            //
            chipCategories.Dock = DockStyle.Fill;
            chipCategories.Margin = new Padding(4, 2, 4, 2);
            chipCategories.Name = "chipCategories";
            chipCategories.TabIndex = 1;
            chipCategories.SelectedIndexChanged += chipCategories_SelectedIndexChanged;
            //
            // noteList
            //
            noteList.Dock = DockStyle.Fill;
            noteList.Margin = new Padding(0, 4, 0, 0);
            noteList.Name = "noteList";
            noteList.TabIndex = 2;
            noteList.SelectionChanged += noteList_SelectionChanged;
            noteList.DeleteRequested += noteList_DeleteRequested;
            noteList.ItemActivated += noteList_ItemActivated;
            //
            // lblNoteCount
            //
            lblNoteCount.Dock = DockStyle.Fill;
            lblNoteCount.Font = new Font("Segoe UI", 8.5F);
            lblNoteCount.Margin = new Padding(8, 0, 3, 0);
            lblNoteCount.Name = "lblNoteCount";
            lblNoteCount.Tag = "muted";
            lblNoteCount.Text = "0 not";
            lblNoteCount.TextAlign = ContentAlignment.MiddleLeft;
            //
            // transitionOverlay
            //
            transitionOverlay.Location = new Point(0, 0);
            transitionOverlay.Name = "transitionOverlay";
            transitionOverlay.Size = new Size(10, 10);
            transitionOverlay.TabIndex = 2;
            //
            // tlpEditor
            //
            tlpEditor.ColumnCount = 1;
            tlpEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpEditor.Controls.Add(txtTitle, 0, 0);
            tlpEditor.Controls.Add(tlpMeta, 0, 1);
            tlpEditor.Controls.Add(pnlContent, 0, 2);
            tlpEditor.Controls.Add(lblDates, 0, 3);
            tlpEditor.Dock = DockStyle.Fill;
            tlpEditor.Location = new Point(0, 0);
            tlpEditor.Name = "tlpEditor";
            tlpEditor.Padding = new Padding(18, 10, 20, 2);
            tlpEditor.RowCount = 4;
            tlpEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
            tlpEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            tlpEditor.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            tlpEditor.Size = new Size(765, 640);
            tlpEditor.TabIndex = 0;
            tlpEditor.Visible = false;
            //
            // txtTitle
            //
            txtTitle.BorderStyle = BorderStyle.None;
            txtTitle.Dock = DockStyle.Fill;
            txtTitle.Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold);
            txtTitle.Margin = new Padding(6, 10, 3, 3);
            txtTitle.MaxLength = 120;
            txtTitle.Name = "txtTitle";
            txtTitle.PlaceholderText = "Başlık";
            txtTitle.TabIndex = 0;
            txtTitle.Tag = "heading";
            txtTitle.TextChanged += Editor_TextChanged;
            //
            // tlpMeta
            //
            tlpMeta.ColumnCount = 2;
            tlpMeta.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220F));
            tlpMeta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpMeta.Controls.Add(pnlCategory, 0, 0);
            tlpMeta.Controls.Add(pnlTags, 1, 0);
            tlpMeta.Dock = DockStyle.Fill;
            tlpMeta.Margin = new Padding(0);
            tlpMeta.Name = "tlpMeta";
            tlpMeta.RowCount = 1;
            tlpMeta.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpMeta.TabIndex = 1;
            //
            // pnlCategory
            //
            pnlCategory.Controls.Add(txtCategory);
            pnlCategory.Cursor = Cursors.IBeam;
            pnlCategory.Dock = DockStyle.Fill;
            pnlCategory.Glyph = "";
            pnlCategory.Margin = new Padding(3, 5, 8, 5);
            pnlCategory.Name = "pnlCategory";
            pnlCategory.Padding = new Padding(32, 9, 10, 4);
            pnlCategory.TabIndex = 0;
            //
            // txtCategory
            //
            txtCategory.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            txtCategory.AutoCompleteSource = AutoCompleteSource.CustomSource;
            txtCategory.BorderStyle = BorderStyle.None;
            txtCategory.Dock = DockStyle.Fill;
            txtCategory.MaxLength = 40;
            txtCategory.Name = "txtCategory";
            txtCategory.PlaceholderText = "Kategori";
            txtCategory.TabIndex = 0;
            txtCategory.TextChanged += Editor_TextChanged;
            //
            // pnlTags
            //
            pnlTags.Controls.Add(txtTags);
            pnlTags.Cursor = Cursors.IBeam;
            pnlTags.Dock = DockStyle.Fill;
            pnlTags.Glyph = "";
            pnlTags.Margin = new Padding(0, 5, 0, 5);
            pnlTags.Name = "pnlTags";
            pnlTags.Padding = new Padding(32, 9, 10, 4);
            pnlTags.TabIndex = 1;
            //
            // txtTags
            //
            txtTags.BorderStyle = BorderStyle.None;
            txtTags.Dock = DockStyle.Fill;
            txtTags.Name = "txtTags";
            txtTags.PlaceholderText = "Etiketler: ders, oop, sınav";
            txtTags.TabIndex = 0;
            txtTags.TextChanged += Editor_TextChanged;
            //
            // pnlContent
            //
            pnlContent.Controls.Add(txtContent);
            pnlContent.CornerRadius = 8;
            pnlContent.Cursor = Cursors.IBeam;
            pnlContent.Dock = DockStyle.Fill;
            pnlContent.Margin = new Padding(3, 8, 0, 4);
            pnlContent.Name = "pnlContent";
            pnlContent.Padding = new Padding(18, 14, 4, 10);
            pnlContent.TabIndex = 2;
            pnlContent.UnderlineOnFocus = false;
            //
            // txtContent
            //
            txtContent.AcceptsReturn = true;
            txtContent.AcceptsTab = true;
            txtContent.BorderStyle = BorderStyle.None;
            txtContent.Dock = DockStyle.Fill;
            txtContent.Font = new Font("Segoe UI", 11.25F);
            txtContent.Multiline = true;
            txtContent.Name = "txtContent";
            txtContent.PlaceholderText = "Yazmaya başlayın… (otomatik kaydedilir)";
            txtContent.ScrollBars = ScrollBars.Vertical;
            txtContent.TabIndex = 0;
            txtContent.TextChanged += Editor_TextChanged;
            txtContent.KeyUp += txtContent_CaretMoved;
            txtContent.MouseUp += txtContent_CaretMoved;
            txtContent.Enter += txtContent_CaretMoved;
            txtContent.MouseWheel += txtContent_MouseWheel;
            //
            // lblDates
            //
            lblDates.Dock = DockStyle.Fill;
            lblDates.Font = new Font("Segoe UI", 8.5F);
            lblDates.Margin = new Padding(8, 0, 3, 0);
            lblDates.Name = "lblDates";
            lblDates.Tag = "muted";
            lblDates.TextAlign = ContentAlignment.MiddleLeft;
            //
            // emptyState
            //
            emptyState.Dock = DockStyle.Fill;
            emptyState.Location = new Point(0, 0);
            emptyState.Name = "emptyState";
            emptyState.Size = new Size(765, 640);
            emptyState.Subtitle = "Soldan bir not seçin ya da Ctrl+N ile yeni bir not oluşturun.";
            emptyState.TabIndex = 1;
            emptyState.Title = "Not seçilmedi";
            //
            // autoSaveTimer
            //
            autoSaveTimer.Interval = 1500;
            autoSaveTimer.Tick += autoSaveTimer_Tick;
            //
            // toolTip
            //
            toolTip.SetToolTip(btnNew, "Yeni not (Ctrl+N)");
            //
            // MainForm
            //
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1100, 700);
            Controls.Add(splitMain);
            Controls.Add(statusStrip);
            Controls.Add(menuStrip);
            Font = new Font("Segoe UI", 9.75F);
            KeyPreview = true;
            MainMenuStrip = menuStrip;
            MinimumSize = new Size(820, 520);
            Name = "MainForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "YMH219 · Not Defteri";
            FormClosing += MainForm_FormClosing;
            Load += MainForm_Load;
            menuStrip.ResumeLayout(false);
            menuStrip.PerformLayout();
            statusStrip.ResumeLayout(false);
            statusStrip.PerformLayout();
            pnlContent.ResumeLayout(false);
            pnlContent.PerformLayout();
            pnlTags.ResumeLayout(false);
            pnlTags.PerformLayout();
            pnlCategory.ResumeLayout(false);
            pnlCategory.PerformLayout();
            tlpMeta.ResumeLayout(false);
            tlpEditor.ResumeLayout(false);
            tlpEditor.PerformLayout();
            pnlSearch.ResumeLayout(false);
            pnlSearch.PerformLayout();
            tlpSidebarHeader.ResumeLayout(false);
            tlpLeft.ResumeLayout(false);
            splitMain.Panel1.ResumeLayout(false);
            splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitMain).EndInit();
            splitMain.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private MenuStrip menuStrip;
        private ToolStripMenuItem mnuFile;
        private ToolStripMenuItem mnuNew;
        private ToolStripMenuItem mnuSave;
        private ToolStripMenuItem mnuExport;
        private ToolStripSeparator mnuFileSep1;
        private ToolStripMenuItem mnuBackup;
        private ToolStripMenuItem mnuOpenFolder;
        private ToolStripSeparator mnuFileSep2;
        private ToolStripMenuItem mnuExit;
        private ToolStripMenuItem mnuEdit;
        private ToolStripMenuItem mnuFind;
        private ToolStripSeparator mnuEditSep1;
        private ToolStripMenuItem mnuNextNote;
        private ToolStripMenuItem mnuPrevNote;
        private ToolStripSeparator mnuEditSep2;
        private ToolStripMenuItem mnuRevert;
        private ToolStripMenuItem mnuPin;
        private ToolStripSeparator mnuEditSep3;
        private ToolStripMenuItem mnuDelete;
        private ToolStripSeparator mnuEditSep4;
        private ToolStripMenuItem mnuSpelling;
        private ToolStripMenuItem mnuSpellEnable;
        private ToolStripMenuItem mnuSpellNext;
        private ToolStripSeparator mnuSpellSep;
        private ToolStripMenuItem mnuView;
        private ToolStripMenuItem mnuTheme;
        private ToolStripMenuItem mnuThemeSystem;
        private ToolStripMenuItem mnuThemeLight;
        private ToolStripMenuItem mnuThemeDark;
        private ToolStripMenuItem mnuAccent;
        private ToolStripMenuItem mnuTone;
        private ToolStripMenuItem mnuPalette;
        private ToolStripSeparator mnuViewSep1;
        private ToolStripMenuItem mnuZoom;
        private ToolStripMenuItem mnuZoomIn;
        private ToolStripMenuItem mnuZoomOut;
        private ToolStripMenuItem mnuZoomReset;
        private ToolStripMenuItem mnuStatusBar;
        private ToolStripMenuItem mnuWordWrap;
        private ToolStripSeparator mnuViewSep2;
        private ToolStripMenuItem mnuAnimations;
        private ToolStripMenuItem mnuHelp;
        private ToolStripMenuItem mnuAbout;
        private ToolStripButton tsbTheme;
        private ToolStripButton tsbExport;
        private ToolStripSeparator tsSep1;
        private ToolStripButton tsbDelete;
        private ToolStripButton tsbRevert;
        private ToolStripButton tsbPin;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel lblStatus;
        private ToolStripStatusLabel lblCaret;
        private ToolStripStatusLabel lblStats;
        private ToolStripStatusLabel lblSpelling;
        private ToolStripStatusLabel lblZoom;
        private ToolStripStatusLabel lblEncoding;
        private ToolStripStatusLabel lblSaveState;
        private SplitContainer splitMain;
        private TableLayoutPanel tlpLeft;
        private TableLayoutPanel tlpSidebarHeader;
        private Controls.RoundedPanel pnlSearch;
        private TextBox txtSearch;
        private Controls.ModernButton btnNew;
        private Controls.ChipBar chipCategories;
        private Controls.NoteListView noteList;
        private Label lblNoteCount;
        private Controls.TransitionOverlay transitionOverlay;
        private TableLayoutPanel tlpEditor;
        private TextBox txtTitle;
        private TableLayoutPanel tlpMeta;
        private Controls.RoundedPanel pnlCategory;
        private TextBox txtCategory;
        private Controls.RoundedPanel pnlTags;
        private TextBox txtTags;
        private Controls.RoundedPanel pnlContent;
        private Controls.SpellCheckTextBox txtContent;
        private Label lblDates;
        private Controls.EmptyStateView emptyState;
        private System.Windows.Forms.Timer autoSaveTimer;
        private ToolTip toolTip;
    }
}
