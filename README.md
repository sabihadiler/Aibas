# Aibas v1.0 - Çevrimdışı (Offline) Veri İnceleme ve Karşılaştırma Platformu

**Aibas v1.0**, yazılım geliştirme, veri tabanı yönetimi, iş analizi ve operasyon ekiplerinin günlük veri inceleme, biçimlendirme ve karşılaştırma süreçlerini optimize etmek amacıyla geliştirilmiş yüksek performanslı ve güvenli bir masaüstü uygulamasıdır.

---

## 🔒 Güvenlik & KVKK Odak Noktası
Yazılım ekiplerinin entegrasyon loglarını (JSON/XML) biçimlendirmek veya iki servis yanıtını karşılaştırmak için çevrimiçi (online) üçüncü taraf araçları kullanması, hassas bankacılık ve müşteri verilerinin dışarıya sızması yönünde büyük bir risk oluşturmaktadır. 

**Aibas v1.0**, tüm veri ayrıştırma, formatlama ve karşılaştırma işlemlerini **tamamen çevrimdışı (offline)** olarak kullanıcının kendi bilgisayarında gerçekleştirir. Böylece hassas verilerin üçüncü taraf platformlara taşınma ihtiyacını ortadan kaldırarak **%100 veri güvenliği ve KVKK uyumluluğu** sağlar.

---

## ✨ Temel Özellikler

### 1. Format / Decompress (Biçimlendirme & Veri Çözme)
* **Otomatik Algılama & Biçimlendirme:** Ham XML ve JSON verilerini tek tıkla standart ve okunaklı formata dönüştürür.
* **Sıkıştırılmış Veri Çözme (Decompress):** Tek satıra sıkıştırılmış (compressed) log verilerini milisaniyeler içinde çözer.
* **Ağaç Görünümü (Tree View):** Verileri katlanabilir düğümler halinde hiyerarşik olarak sunarak karmaşık veri şemalarını okumayı kolaylaştırır.
* **Tıkla-Kopyala (Copy at Click):** Listelenen veya ağaçta seçilen verilerin üzerine tek tıkla tıklanarak panoya kopyalanmasını sağlar.
* **Katlanabilir Bloklar (Collapsible Blocks):** Büyük kod yığınlarında satır gruplarını daraltıp genişleterek okunabilirliği artırır.

### 2. Gelişmiş Metin Editörü (Text View)
* Sektör standardı **AvalonEdit** entegrasyonu sayesinde, 6000 satırı aşan büyük XML/JSON dosyalarında dahi donma yaşanmadan yüksek performanslı metin yükleme, düzenleme ve syntax renklendirmesi sunar.

### 3. Semantik Karşılaştırma Motoru (Compare Engine)
* SQL, JSON, XML ve düz metinleri karşılaştırmak için üç farklı mod sunar:
  * **Side-by-Side (Yan Yana):** Değişiklikleri yan yana panellerde yeşil (eklenen) ve kırmızı (silinen) renklerle vurgular.
  * **Unified (Birleşik):** Değişiklikleri tek bir akışta birleştirerek alt alta gösterir.
  * **Detailed Analysis (Detaylı Analiz):** Eşleşen satırları gizleyerek yalnızca değişen alanları "ADDED" ve "REMOVED" etiketleriyle listeler.
* **Sync Scroll (Senkronize Kaydırma):** İki paneli eş zamanlı olarak kaydırarak farkların takibini kolaylaştırır.
* **Değişiklik Navigasyonu:** Farklar arasında "Previous Change" ve "Next Change" butonlarıyla hızlıca geçiş yapmayı sağlar.

---

## 🛠️ Teknik Mimari & Kullanılan Teknolojiler
* **Platform & Dil:** C# .NET Framework v4.8, WPF (Windows Presentation Foundation) & XAML
* **Yazılım Mimarisi:** Clean Architecture (Temiz Mimari) & Domain-Driven Design (DDD) tabanlı modüler yapı
* **Kod Editörü:** ICSharpCode.AvalonEdit
* **Fark Algılama Kütüphanesi:** DiffPlex
* **Serileştirme:** System.Text.Json & System.Xml.Linq

---

## 🚀 Çalıştırma ve Kurulum
Uygulama **taşınabilir (portable)** yapıdadır. Herhangi bir kurulum gerektirmeden `Aibas.exe` dosyası üzerinden doğrudan çalıştırılabilir.

Projeyi yerel ortamınızda derlemek için:
1. Repository'yi klonlayın.
2. `BankTool.slnx` veya `BankTooln.UI.csproj` dosyasını **Visual Studio 2022** ile açın.
3. Bağımlılıkları geri yüklemek için NuGet paketlerini restore edin.
4. Projeyi `Debug` veya `Release` modunda derleyip çalıştırın.

---

## 🎓 Geliştirici ve Teşekkür
Bu proje, **İstanbul Arel Üniversitesi Bilgisayar Mühendisliği** son sınıf öğrencisi **Sabiha Nur Diler** tarafından, **VakıfBank Hazine ve Dış İşlemler Uygulama Geliştirme Müdürlüğü** bünyesindeki 3 aylık uzun dönem staj sürecinde geliştirilmiştir.

Staj sürecim boyunca desteklerini esirgemeyen değerli yöneticilerime ve çalışma arkadaşlarıma teşekkürlerimi sunarım:
* **Erdal Akyıldız** (Hazine ve Dış İşlemler Uygulama Geliştirme Müdürü)
* **Sadık Çamcı** (Teknik Müdür & Mentör)
* **Gizem Çetin Göveç**
* **Enes Öztaş**
* **Bahadır Alp Yolcu**
* **Erkan Yağmur**
* **Göksel Çüryan**
* Ve tüm VakıfBank Hazine ve Dış İşlemler Uygulama Geliştirme ekibi.
