# Git Commit Planı (6 Adım)

Her adım tek bir katmanı ekler; böylece geçmiş, mimarinin aşağıdan yukarıya
(model → veri → iş mantığı → arayüz) nasıl kurulduğunu anlatır. Her commit'ten önce o
katmanın kodunu okuyup anladığınızdan emin olun — sözlü savunmada sorular buradan gelir.

> Not: Giriş noktası (`Program.cs`) 5. adımda eklendiği için 2–4. adımlarda proje
> tek başına derlenmez (CS5001: Main yok). Bu, katman katman ilerleyen geçmişte normaldir.

---

### 0. Depoyu başlatın
```powershell
cd YMH219-NotepadApp
git init -b main
```

### 1. Proje iskeleti
```powershell
git add .gitignore YMH219-NotepadApp.sln NotepadApp/NotepadApp.csproj
git commit -m "chore: .NET 8 WinForms çözüm iskeleti ve .gitignore eklendi"
```

### 2. Alan modeli
```powershell
git add NotepadApp/Models/
git commit -m "feat(models): kapsüllenmiş Note varlığı, NoteMemento ve JSON zarf modeli eklendi" -m "- Note: private set, SHA-256 ContentHash, Update/SetPinned/Restore
- NoteMemento: değişmez sürüm anlık görüntüsü (record)
- NotesDocument: schemaVersion içeren kök nesne
- LoadResult / LoadStatus: yükleme sonucu"
```

### 3. Veri erişim katmanı
```powershell
git add NotepadApp/Interfaces/ NotepadApp/Services/JsonNoteRepository.cs
git commit -m "feat(data): INoteRepository ve çökmeye dayanıklı JsonNoteRepository eklendi" -m "- .tmp dosyasına yaz, doğrula, File.Replace ile atomik değiştir
- Bozuk JSON'u notes_corrupted_<tarih>.bak olarak karantinaya al
- .tmp ve notes.json.bak üzerinden otomatik kurtarma
- Okunamayan dosyada yazma koruması, zaman damgalı yedekler"
```

### 4. İş mantığı
```powershell
git add NotepadApp/Services/NoteManager.cs NotepadApp/Services/TextAnalyzer.cs NotepadApp/Services/NoteExporter.cs NotepadApp/Services/SettingsStore.cs NotepadApp/Services/WindowsSpellChecker.cs
git commit -m "feat(services): NoteManager ile arama, sabitleme sıralaması ve Memento geçmişi eklendi" -m "- CRUD, çok kelimeli ve #etiket araması, kategori filtresi
- Stack<NoteMemento> ile not başına geri alma (en fazla 50 sürüm)
- Kelime/karakter/okuma süresi analizi, TXT dışa aktarma, settings.json deposu
- Windows Yazım Denetimi API'si ile Türkçe yazım denetimi servisi"
```

### 5. Kullanıcı arayüzü
```powershell
git add NotepadApp/Theming/ NotepadApp/Controls/ NotepadApp/Forms/ NotepadApp/Program.cs
git commit -m "feat(ui): Windows 11 Not Defteri'nden esinlenen animasyonlu arayüz eklendi" -m "- Özel çizilmiş not listesi: hover/basılı durumları, kayan seçim, yeniden sıralama animasyonu
- Dokunmatik kaydırma (momentum + lastik bant), kategori çipleri, sayfa ve tema geçişleri
- Sistem teması/vurgu rengi, başlık çubuğu rengi, Ctrl+tekerlek yakınlaştırma, Sat/Süt durum çubuğu
- Üzerine gelince açılan menüler, Kişiselleştir paneli (vurgu rengi + zemin tonu)
- Hatalı kelimelerin altını dalgalı çizen editör ve sağ tık öneri menüsü
- 1,5 sn debounce otomatik kayıt, global hata yakalama ve tek örnek (Mutex) kontrolü"
```

### 6. Dokümantasyon
```powershell
git add README.md docs/
git commit -m "docs: README, mimari diyagram, commit planı ve ekran görüntüleri eklendi"
```

### GitHub'a gönderme
```powershell
git remote add origin https://github.com/<kullanici-adi>/YMH219-NotepadApp.git
git push -u origin main
```

> İpucu: `dark.png`, `light.png` ve `transition.png` örnek verilerle hazır. Eksik olan
> `docs/screenshots/recovery.png` görüntüsünü (bozuk dosya uyarısı) 6. adımdan önce siz alın.
