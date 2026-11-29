# 📝 YMH219 Not Defteri

**Öğrenci:** Enes ALADAĞ  ·  **Öğrenci No:** 250541128

> **YMH 219 – Nesne Tabanlı Programlama** dersi kapsamında C# / .NET 8 Windows Forms ile geliştirilmiş,
> katmanlı mimariye sahip, çökmeye dayanıklı bir masaüstü not uygulaması.

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4) ![WinForms](https://img.shields.io/badge/UI-Windows%20Forms-0078D4) ![Lisans](https://img.shields.io/badge/lisans-MIT-green)

---

## 📌 İçindekiler
1. [Proje Amacı](#-proje-amacı)
2. [Kullanılan Teknolojiler](#-kullanılan-teknolojiler--nuget-paketleri)
3. [Özellikler](#-özellikler)
4. [Ekran Görüntüleri](#-ekran-görüntüleri)
5. [Mimari Yapı](#-mimari-yapı)
6. [Kullanılan OOP İlkeleri ve Tasarım Desenleri](#-kullanılan-oop-ilkeleri-ve-tasarım-desenleri)
7. [Veri Kalıcılığı ve Hata Yönetimi](#-veri-kalıcılığı-ve-hata-yönetimi)
8. [Kurulum ve Çalıştırma](#-kurulum-ve-çalıştırma)
9. [Klavye Kısayolları](#-klavye-kısayolları)
10. [Bilinen Sınırlamalar](#-bilinen-sınırlamalar)
11. [Geliştirme Yol Haritası](#-geliştirme-yol-haritası)

---

## 🎯 Proje Amacı
Bu proje; kapsülleme, soyutlama, arayüz tabanlı programlama ve sorumlulukların ayrılması
(Separation of Concerns) gibi nesne tabanlı programlama ilkelerinin **gerçek bir masaüstü uygulamasında**
nasıl uygulandığını göstermek amacıyla geliştirilmiştir. Klasik "form içine her şeyi yaz" yaklaşımı yerine
model, veri erişimi, iş mantığı ve sunum katmanları birbirinden ayrılmıştır.

## 🛠 Kullanılan Teknolojiler / NuGet Paketleri
| Teknoloji | Görevi |
|---|---|
| C#, .NET 8 (`net8.0-windows`), Windows Forms | Uygulama ve arayüz |
| `System.Text.Json` | Notların JSON olarak serileştirilmesi |
| `System.IO` (`File`, `StreamWriter`) | Dosyaya yazma, okuma, `.txt` dışa aktarma |
| Windows Spell Checking API (COM) | Yazım denetimi |

**Harici NuGet paketi kullanılmamıştır;** her şey .NET ve Windows ile gelen bileşenlerdir.

## ✨ Özellikler
| Kategori | Özellik |
|---|---|
| **Temel** | Not ekleme, listeleme, düzenleme, silme |
| **Kalıcılık** | `System.Text.Json` ile JSON'a otomatik kayıt / yükleme |
| **Dışa aktarma** | Seçili notu başlık bilgileriyle `.txt` olarak kaydetme |
| **Zaman bilgisi** | Her notta oluşturma ve son güncelleme tarihi |
| **Otomatik kayıt** | Yazma durduktan 1,5 sn sonra kayıt (debounce), durum çubuğunda `Kaydedildi ✓` |
| **Sürüm geçmişi** | `Stack<NoteMemento>` ile oturum içi "Önceki Sürüme Dön" (Memento deseni) |
| **Sabitleme** | 📌 Sabitlenen notlar her zaman listenin en üstünde |
| **Arama** | Başlık / içerik / kategori / etiket içinde anlık, çok kelimeli arama; `#etiket` ile yalnızca etiket araması |
| **Filtreleme** | Kategoriye göre filtre |
| **İstatistik** | Kelime, karakter sayısı ve tahmini okuma süresi (200 kelime/dk) |
| **Bütünlük** | Her notta SHA-256 içerik özeti; dosya dışarıdan değiştirilirse uyarı |
| **Dayanıklılık** | Atomik yazma, bozuk dosya karantinası, `.tmp`'den kurtarma, otomatik yedek |
| **Arayüz** | Windows 11 Not Defteri'nden esinlenen Fluent tasarım, sistem teması ve vurgu rengi, animasyonlu geçişler |
| **Dokunmatik** | Parmakla kaydırma, momentum (atalet), lastik bant efekti, basınca içe göçen kartlar/butonlar |
| **Görünüm** | Ctrl+tekerlek yakınlaştırma, sözcük kaydırma, durum çubuğunda satır/sütun, hatırlanan pencere düzeni |
| **Menüler** | Dosya/Düzen/Görünüm tıklamadan, üzerine gelince açılır; menüler ve alt menüler arasında fareyle gezilir |
| **Renk paleti** | "Kişiselleştir" paneli: tema modu × 8 vurgu rengi × 4 zemin tonu (Varsayılan, Kağıt, Gece mavisi, Mürekkep) |
| **Yazım denetimi** | Windows'un Türkçe sözlüğüyle hatalı ve dile uymayan kelimelerin altı kırmızı dalgalı çizilir; sağ tıkla öneri |

## 🎨 Arayüz: Windows 11 Not Defteri Analizi
Arayüz, Windows 11'in yerleşik Not Defteri uygulaması incelenerek yeniden tasarlandı.
Harici bir UI kütüphanesi kullanılmadı; tüm kontroller saf WinForms ile özel olarak çizildi.

| Windows 11 Not Defteri | Bu projede |
|---|---|
| Başlık çubuğu içerikle aynı renkte, tek parça pencere | DWM API ile başlık çubuğu rengi tema arka planına eşitlenir |
| Sistem temasını (açık/koyu) ve vurgu rengini izler | `Sistem ayarını kullan` varsayılan; Windows'ta tema değişince anında uyum |
| Segoe UI Variable yazı tipi, Segoe Fluent Icons ikonları | Aynı yazı tipleri; ikonlar fonttan üretildiği için her DPI'da keskin |
| Sade menü + sağda ikon butonları | Araç çubuğu kaldırıldı; ikonlar menü çubuğunun sağında |
| Yuvarlatılmış hover/basılı durumları, yuvarlak köşeli menüler | Özel `ToolStripRenderer` + Windows 11 popup köşe yuvarlatma |
| Odakta alttan açılan vurgu çizgisi olan metin kutuları | `RoundedPanel`: çizgi ortadan iki yana animasyonla açılır |
| Ctrl+tekerlek / Ctrl+Artı/Eksi/0 yakınlaştırma | Aynı kısayollar, %50–%300 |
| Durum çubuğu: Sat/Süt, yakınlaştırma, kodlama | Sat/Süt, seçim, kelime/karakter, okuma süresi, %, UTF-8, kayıt durumu |
| Sekmeler arası Ctrl+Tab | Notlar arası Ctrl+Tab / Ctrl+Shift+Tab |
| Pencere boyutu ve ayarlar hatırlanır | `settings.json` (tema, yakınlaştırma, kaydırma, pencere, kenar çubuğu) |
| Windows "Animasyon efektleri" kapalıysa animasyon yok | `AnimationClock` sistem ayarını okur; ayrıca menüden kapatılabilir |

**Animasyonlar (tümü ~60 FPS, tek ortak saatten beslenir):**
- **Not listesi:** Üzerine gelince yumuşak açılan arka plan; seçim vurgusu bir karttan diğerine kayar ve kayarken vurgu çubuğu uzar. Sabitleme veya düzenleme sırayı değiştirince kartlar yeni yerlerine kayar, silinince alttakiler boşluğu kapatır. Aramada kartlar sırayla aşağıdan belirir.
- **Sayfa geçişi:** Not değişince içerik, listedeki yöne göre aşağıdan veya yukarıdan kayarak belirir.
- **Tema değişimi:** Eski görünüm yenisine çapraz geçişle dönüşür.
- **Kategori çipleri:** Seçim hapı yeni çipe kayarak gider; yazı rengi vurgunun üzerine bindiği oranda değişir.
- **Kaydırma:** Tekerlek ve dokunmatik yüzeyde yumuşak kaydırma; parmakla sürüklemede momentum ve sınırda lastik bant. İnce kaydırma çubuğu yalnızca kaydırırken görünür, üzerine gelince kalınlaşır.

### Üzerine gelince açılan menüler
- Fare bir menü başlığında ~140 ms durursa menü açılır. Üzerinden geçip gitmek menüyü açmaz.
- Bir menü açıkken diğer başlıklara geçilince o menü açılır. Alt menüler (Tema, Vurgu rengi…) de üzerine gelince açılır.
- Fare menüden çıkınca ~0,4 sn beklenir, sonra menü kapanır. Böylece kısa bir taşma menüyü kapatmaz.
- Fareyle açılmış menüye tıklanırsa menü sabitlenir ve dışarı tıklanana kadar açık kalır.
- Tüm açılır menüler yumuşakça belirir (fade-in).

### Renk paleti
Sağ üstteki tema düğmesi (☀) veya **Görünüm › Renk paleti…** "Kişiselleştir" panelini açar:
- **Tema:** Sistem / Açık / Koyu (kayan seçim hapı)
- **Vurgu rengi:** Windows vurgu rengi (A), Lavanta, Okyanus, Turkuaz, Zümrüt, Gün batımı, Gül, Grafit. Üzerine gelince daire büyür ve adı görünür. Her rengin açık ve koyu tema için ayrı, okunabilir tonu var.
- **Zemin tonu:** Varsayılan, Kağıt (sıcak, sepya), Gece mavisi, Mürekkep (saf beyaz / OLED siyahı). Kartlar sayfanın küçük bir önizlemesidir.

Seçimler panel açıkken çapraz geçişle anında uygulanır ve `settings.json` dosyasına kaydedilir. Aynı seçenekler klavyeyle de kullanılabilsin diye **Görünüm › Vurgu rengi / Zemin tonu** menülerinde de var.

### Yazım denetimi
- Windows'un yerleşik Yazım Denetimi API'si kullanılır (Windows 11 Not Defteri ve Edge de bunu kullanır). Ek sözlük dosyası gerekmez.
- Yazma durduktan ~0,45 sn sonra metin denetlenir:
  - **Kırmızı dalga:** Sözlükte olmayan kelimeler. Yazım hataları ("toplanti") ve Türkçeye uymayan yabancı kelimeler ("english") bu gruptadır.
  - **Mavi dalga:** Art arda tekrarlanan kelimeler ("ve ve").
- **Sağ tık menüsü:** Öneriler (tıklayınca değiştirir, Ctrl+Z ile geri alınır), "Sözlüğe ekle", "Tümünü yoksay" ve standart Kes/Kopyala/Yapıştır komutları.
- Durum çubuğu hata sayısını gösterir. Göstergeye tıklamak veya **F7** sonraki hataya gider.
- **Düzen › Yazım denetimi:** Denetim açılıp kapatılabilir; sistemde birden fazla sözlük yüklüyse denetim dili buradan seçilir.

## 🖼 Ekran Görüntüleri
| Koyu Tema | Açık Tema |
|---|---|
| ![Koyu tema](docs/screenshots/dark.png) | ![Açık tema](docs/screenshots/light.png) |

| Not Geçişi (animasyonun ara karesi) | Bozuk Dosya Kurtarma Uyarısı |
|---|---|
| ![Geçiş](docs/screenshots/transition.png) | ![Kurtarma](docs/screenshots/recovery.png) |

## 🏛 Mimari Yapı

### Klasör Yapısı
```
YMH219-NotepadApp/
├── YMH219-NotepadApp.sln
├── README.md
├── .gitignore
├── docs/
│   ├── COMMIT_PLAN.md
│   └── screenshots/
└── NotepadApp/
    ├── NotepadApp.csproj
    ├── Program.cs                  → Giriş noktası + Composition Root + global hata yakalama
    ├── Models/                     → ALAN KATMANI (UI ve dosya sisteminden bağımsız)
    │   ├── Note.cs                 → Kapsüllenmiş not varlığı (Memento "Originator")
    │   ├── NoteMemento.cs          → Değişmez sürüm anlık görüntüsü (record)
    │   ├── NotesDocument.cs        → JSON kök zarfı (schemaVersion + notes)
    │   ├── LoadResult.cs           → Yükleme sonucu + LoadStatus enum
    │   ├── AppSettings.cs          → Görünüm tercihleri + ThemeMode enum
    │   └── SpellingIssue.cs        → Yazım sorunu (konum, kelime, düzeltme türü)
    ├── Interfaces/
    │   ├── INoteRepository.cs      → Veri erişim sözleşmesi (soyutlama)
    │   ├── ISpellCheckService.cs   → Yazım denetimi sözleşmesi
    │   └── IThemeable.cs           → Kendini boyayan kontrollerin sözleşmesi (çok biçimlilik)
    ├── Services/                   → VERİ ERİŞİMİ + İŞ MANTIĞI
    │   ├── JsonNoteRepository.cs   → Atomik JSON deposu, kurtarma, yedekleme
    │   ├── NoteManager.cs          → CRUD, arama, sıralama, geçmiş (Caretaker)
    │   ├── WindowsSpellChecker.cs  → Windows Yazım Denetimi API'si (COM) sarmalayıcısı
    │   ├── SettingsStore.cs        → settings.json okuma/yazma
    │   ├── TextAnalyzer.cs         → Kelime/karakter/okuma süresi
    │   └── NoteExporter.cs         → .txt dışa aktarma
    ├── Theming/                    → GÖRÜNÜM ALTYAPISI
    │   ├── Animation.cs            → AnimationClock (ortak saat), Tween, Easing, AnimationDriver
    │   ├── ThemePalette.cs         → Renk token'ları (Koyu / Açık / sistem vurgu rengi)
    │   ├── PalettePresets.cs       → Hazır vurgu renkleri ve zemin tonları
    │   ├── ThemeManager.cs         → Tema uygulama, başlık çubuğu (DWM), menü renderer
    │   ├── SystemTheme.cs          → Windows tema ve vurgu rengini okur
    │   ├── FluentIcons.cs          → Segoe Fluent Icons ikonları + UiFonts
    │   └── Gfx.cs                  → Yuvarlak köşe çizimi, renk karıştırma
    ├── Controls/                   → ÖZEL ÇİZİLMİŞ KONTROLLER
    │   ├── NoteListView.cs         → Animasyonlu, dokunmatik destekli not listesi
    │   ├── ChipBar.cs              → Kayan seçimli kategori çipleri
    │   ├── KineticScroller.cs      → Momentumlu kaydırma motoru (liste ve çipler ortak kullanır)
    │   ├── RoundedPanel.cs         → Windows 11 tarzı giriş kutusu kabı
    │   ├── SpellCheckTextBox.cs    → Hatalı kelimelerin altını dalgalı çizen metin kutusu
    │   ├── HoverMenuController.cs  → Üzerine gelince açılan menüler + menü belirme animasyonu
    │   ├── ThemeFlyout.cs          → "Kişiselleştir" paneli (tema, vurgu, zemin)
    │   ├── SwatchPicker.cs         → Renk dairesi / zemin kartı seçicisi
    │   ├── ModernButton.cs         → Animasyonlu Fluent buton
    │   ├── TransitionOverlay.cs    → Sayfa ve tema geçiş animasyonları
    │   └── EmptyStateView.cs       → Boş durum ekranı
    └── Forms/                      → SUNUM KATMANI
        ├── MainForm.cs             → Olay yönetimi, otomatik kayıt, yakınlaştırma, gezinme
        └── MainForm.Designer.cs    → Arayüz yerleşimi
```

### Katmanlar Arası Bağımlılık
```
 MainForm (Sunum)
     │  kullanır
     ▼
 NoteManager (İş Mantığı) ──────► Note / NoteMemento (Model)
     │  yalnızca arayüzü tanır
     ▼
 INoteRepository (Soyutlama)
     ▲  uygular
     │
 JsonNoteRepository (Veri Erişimi) ──► notes.json  (System.Text.Json + System.IO)
```
Bağımlılıklar `Program.cs` içinde elle kurulur (constructor injection):
`JsonNoteRepository → NoteManager → MainForm`.

### Sınıf Diyagramı
```mermaid
classDiagram
    direction LR
    class Note {
        +Guid Id
        +string Title
        +string Content
        +string Category
        +IReadOnlyList~string~ Tags
        +bool IsPinned
        +DateTime CreatedAt
        +DateTime UpdatedAt
        +string ContentHash
        +Update(...) bool
        +SetPinned(bool) bool
        +CreateMemento() NoteMemento
        +Restore(NoteMemento)
        +VerifyIntegrity() bool
    }
    class NoteMemento {
        <<record>>
        +string Title
        +string Content
        +string Category
        +IReadOnlyList~string~ Tags
        +DateTime VersionTimestamp
    }
    class INoteRepository {
        <<interface>>
        +string StoragePath
        +Load() LoadResult
        +Save(IReadOnlyCollection~Note~)
        +CreateBackup(int) string
    }
    class JsonNoteRepository {
        -bool _writeProtected
        +Load() LoadResult
        +Save(...)
        +CreateBackup(int) string
        -RecoverFromCorruption()
        -ReplaceMainFile()
    }
    class NoteManager {
        -List~Note~ _notes
        -Dictionary~Guid, Stack~NoteMemento~~ _history
        +Create() Note
        +Update(...) bool
        +Delete(Guid) bool
        +TogglePin(Guid) bool
        +Revert(Guid) NoteMemento
        +Query(string, string) IReadOnlyList~Note~
        +Save()
    }
    class MainForm {
        -NoteManager _manager
        -Timer autoSaveTimer
    }
    INoteRepository <|.. JsonNoteRepository
    NoteManager --> INoteRepository
    NoteManager "1" o-- "*" Note
    NoteManager ..> NoteMemento : caretaker
    Note ..> NoteMemento : creates
    MainForm --> NoteManager
```

## 🧩 Kullanılan OOP İlkeleri ve Tasarım Desenleri
| İlke / Desen | Projede Nerede? |
|---|---|
| **Kapsülleme** | `Note` sınıfının tüm `set`'leri `private`; değişiklik yalnızca `Update/SetPinned/Restore` ile. `Tags` dışarıya `IReadOnlyList` olarak açılır. |
| **Soyutlama** | `INoteRepository` – iş mantığı verinin JSON'da mı veritabanında mı tutulduğunu bilmez. |
| **Bağımlılığın Tersine Çevrilmesi (DIP)** | `NoteManager` somut sınıfa değil arayüze bağımlı; bağımlılık kurucudan verilir. |
| **Tek Sorumluluk (SRP)** | Dosya işi → `JsonNoteRepository`, kurallar → `NoteManager`, metin analizi → `TextAnalyzer`, ekran → `MainForm`. |
| **Repository Deseni** | `INoteRepository` / `JsonNoteRepository` |
| **Memento Deseni** | Originator: `Note`, Memento: `NoteMemento`, Caretaker: `NoteManager` içindeki `Stack<NoteMemento>` |
| **Değişmez nesneler** | `NoteMemento`, `LoadResult`, `ThemePalette` birer `record`. |
| **Çok biçimlilik** | `ThemeManager` kontrolün türünü bilmeden `IThemeable.ApplyPalette` çağırır; her kontrol kendini farklı boyar. |
| **Kalıtım + override** | Özel kontroller `Control`/`Panel`'den türer; `OnPaint`, `OnMouseDown`, `IsInputKey` gibi metotları ezer. |
| **Kompozisyon** | Kontroller animasyon için kalıtım yerine bir `AnimationDriver` ve `KineticScroller` nesnesi barındırır. |
| **Composition Root** | Tüm nesne grafiği `Program.Main` içinde kurulur. |

## 💾 Veri Kalıcılığı ve Hata Yönetimi
Veriler `%AppData%\YMH219-NotepadApp\` altında tutulur:

| Dosya | Amaç |
|---|---|
| `notes.json` | Ana veri dosyası |
| `notes.json.tmp` | Kayıt sırasında kullanılan geçici dosya |
| `notes.json.bak` | Bir önceki başarılı kayıt (önceki nesil) |
| `notes_corrupted_yyyyMMdd_HHmmss.bak` | Karantinaya alınmış bozuk dosya |
| `backups/notes_*.json` | Her oturum başında alınan otomatik yedekler (son 10) |
| `settings.json` | Görünüm tercihleri (bozuksa sessizce varsayılana döner) |
| `errors.log` | Beklenmeyen hataların kaydı |

**Atomik yazma akışı:**
1. JSON, `notes.json.tmp` dosyasına `StreamWriter` ile yazılır ve `FileOptions.WriteThrough` + `Flush(true)` ile diske boşaltılır.
2. Geçici dosya `StreamReader` ile geri okunup ayrıştırılır, not sayısı doğrulanır.
3. `File.Replace` ile ana dosyanın yerine geçirilir; eski dosya `notes.json.bak` olur.

**Hata senaryoları:**
| Senaryo | Davranış |
|---|---|
| `notes.json` yok | Boş liste ile başlar, ilk kayıtta dosya oluşturulur. |
| Kayıt sırasında çökme (`notes.json` yok, `.tmp` sağlam) | Notlar `.tmp`'den kurtarılır, kullanıcı bilgilendirilir. |
| `notes.json` bozuk / boş | Dosya `notes_corrupted_*.bak` olarak yedeklenir; `notes.json.bak` sağlamsa o yüklenir, değilse temiz liste başlatılır. |
| Dosya kilitli / izin yok | Yazma koruması açılır; okunamayan dosyanın üzerine **boş liste yazılmaz**. |
| Dosya elle değiştirilmiş | SHA-256 özetleri eşleşmezse bütünlük uyarısı gösterilir. |
| Kayıt hatası | Uygulama çökmez; durum çubuğunda `Kaydedilemedi ⚠` gösterilir. |
| Beklenmeyen istisna | Global yakalayıcı `errors.log`'a yazar ve kullanıcıya mesaj gösterir. |
| Uygulama iki kez açılır | Mutex ile ikinci örnek engellenir (aynı dosyaya eşzamanlı yazma önlenir). |

## 🚀 Kurulum ve Çalıştırma
**Gereksinimler:** Windows 10/11, [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), Visual Studio 2022 (17.8+) — *".NET masaüstü geliştirme"* iş yükü.

**Visual Studio ile:**
1. Depoyu klonlayın: `git clone https://github.com/<kullanici-adi>/YMH219-NotepadApp.git`
2. `YMH219-NotepadApp.sln` dosyasını açın.
3. `F5` ile çalıştırın.

**Komut satırı ile:**
```powershell
dotnet run --project NotepadApp
```

**Bozuk dosya kurtarmayı test etmek için:** Uygulamayı kapatın, `%AppData%\YMH219-NotepadApp\notes.json`
dosyasının içeriğini bozun (ör. `{ bozuk`) ve uygulamayı yeniden açın.

## ⌨ Klavye Kısayolları
| Kısayol | İşlem |
|---|---|
| `Ctrl + N` | Yeni not |
| `Ctrl + S` | Şimdi kaydet |
| `Ctrl + E` | TXT olarak dışa aktar |
| `Ctrl + F` | Notlarda ara |
| `Ctrl + P` | Sabitle / sabitlemeyi kaldır |
| `Ctrl + Shift + Z` | Önceki sürüme dön |
| `Ctrl + Delete` (listede `Delete`) | Notu sil |
| `Ctrl + Tab` / `Ctrl + Shift + Tab` | Sonraki / önceki not |
| `↑ ↓ Home End PageUp PageDown` | Listede gezinme (liste odaktayken) |
| `Enter` (listede) | Seçili notun içeriğine geç |
| `Ctrl + Artı` / `Ctrl + Eksi` / `Ctrl + 0` | Yakınlaştır / uzaklaştır / sıfırla |
| `Ctrl + Fare tekerleği` | Yakınlaştır / uzaklaştır |
| `F7` | Sonraki yazım hatası |

## ⚠ Bilinen Sınırlamalar
- Sürüm geçmişi **yalnızca oturum içinde** tutulur; uygulama kapatılınca silinir.
- Tüm notlar tek bir JSON dosyasında tutulur; binlerce uzun notta her kayıtta tüm dosya yeniden yazılır.
- İçerik düz metindir; kalın/italik gibi zengin metin biçimlendirmesi yoktur.
- WinForms saydamlığı desteklemediği için geçiş animasyonları içeriğin anlık görüntüsü (`DrawToBitmap`) üzerinden yapılır; animasyon süresince (~0,25 sn) görünen şey bu görüntüdür.
- Başlık çubuğu rengi ve yuvarlak menü köşeleri Windows 11'e özeldir; Windows 10'da yalnızca koyu/açık başlık çubuğu uygulanır.
- Mesaj kutuları ve kategori otomatik tamamlama listesi Windows'un kendi (açık renkli) görünümündedir.
- Yazım denetimi yalnızca not içeriğinde çalışır (başlık ve etiketlerde değil) ve Windows'ta ilgili dilin sözlüğünün yüklü olmasını gerektirir (Ayarlar › Zaman ve dil › Dil). Sözlük yoksa durum çubuğunda "Yazım denetimi yok" görünür, uygulama normal çalışır.
- Yazarken o satırdaki dalgalı çizgiler kısa süre kaybolabilir; yazma durunca yeniden çizilir.
- Üzerine gelince açılma yalnızca uygulama penceresi etkinken çalışır.
- `File.Replace` atomikliği NTFS için geçerlidir; ağ sürücülerinde güvenli geri dönüş yöntemi kullanılır.
- Notlar şifrelenmeden saklanır.
- Birim testleri henüz eklenmemiştir.

## 🗺 Geliştirme Yol Haritası
- [ ] xUnit ile `NoteManager` ve `JsonNoteRepository` birim testleri (sahte `INoteRepository` ile)
- [ ] Markdown önizleme
- [ ] SQLite tabanlı ikinci bir `INoteRepository` uygulaması
- [ ] Not şifreleme (DPAPI)

---
**Ders:** YMH 219 – Nesne Tabanlı Programlama  ·  **Öğrenci:** Enes ALADAĞ  ·  **Öğrenci No:** 250541128

