# YMH219 - ML.NET ile Görüntü Sınıflandırma

Nesne Tabanlı Programlama (YMH 219) dersi için, seçilen çiçek fotoğrafının **papatya**, **gül** veya **ayçiçeği** olduğunu tahmin eden Windows Forms uygulaması.

**Öğrenci:** Muhammed Metin Kızıl
**Öğrenci No:** 250541038

## Kullanılan Teknolojiler / NuGet Paketleri

- C# / .NET 8, Windows Forms
- `Microsoft.ML` 3.0.1
- `Microsoft.ML.Vision` 3.0.1
- `SciSharp.TensorFlow.Redist` 2.3.1

## Kurulum ve Çalıştırma

Gereksinim: 64 bit Windows ve .NET 8 SDK (veya ".NET masaüstü geliştirme" yüklü Visual Studio 2022). İlk derlemede internet gerekir; paketler indirilir (TensorFlow yaklaşık 200 MB).

TensorFlow açılmazsa Microsoft Visual C++ Redistributable (x64) kurulu olmalıdır.

```bash
dotnet run
```

Eğitilmiş model (`models/model.zip`) depodadır; tahmin için eğitim gerekmez.

Denemek için **Görüntü Seç** ile `test-images` klasöründen bir resim aç. Bu resimler eğitimde kullanılmadı.

## Temel Özellikler

- JPG/PNG görüntü seçme ve PictureBox'ta gösterme
- Tahmin edilen kategori, güven skoru ve tüm sınıfların olasılıkları
- Güven %60'ın altındaysa "emin değil" uyarısı
- **Klasör Tahmini** ile bir klasördeki (alt klasörler dahil) tüm resimleri toplu tahmin etme
- Sonuç listesi ve **Sonuçları Kaydet (CSV)** ile dosyaya kaydetme
- **Modeli Eğit** ile kendi veri setinden yeni model eğitme
- Geçersiz dosya, eksik model ve yetersiz veri için hata mesajları

## Veri Seti ve Eğitim

- Kaynak: TensorFlow [flower_photos](https://storage.googleapis.com/download.tensorflow.org/example_images/flower_photos.tgz) veri seti. Fotoğraflar Creative Commons Attribution (CC BY 2.0) lisanslıdır; fotoğrafçıların listesi [LICENSE-fotograflar.txt](LICENSE-fotograflar.txt) dosyasındadır.
- Kullanılan alt küme: 3 kategori, her birinden 150 resim (toplam 450), `data` klasöründe.
- `test-images`: eğitimde kullanılmayan 60 resim (kategori başına 20); model 56 tanesini doğru tahmin etti.
- Klasör adları İngilizce asıllarından (daisy, roses, sunflowers) Türkçeye çevrilmiştir.
- Yöntem: Hazır MobileNetV2 ağıyla aktarımlı öğrenme (transfer learning)
- Ortam: CPU
- Verinin %20'si sınama için ayrıldı; sınama doğruluğu **%92,8**

Yeniden eğitmek için her alt klasörü bir kategori olan bir klasör hazırla (kategori başına en az 10 resim):

```
data/
  papatya/
  gul/
  aycicegi/
```

Uygulamada **Modeli Eğit** düğmesiyle bu klasörü (depodaki `data`) seç. Yeni model uygulamanın çalıştığı klasördeki `models/model.zip` dosyasına yazılır. İlk eğitimde temel ağ internetten indirilir.

## Sınıf Yapısı

| Sınıf | Görevi |
|---|---|
| `ModelInput`, `ModelOutput` | Modelin girdi ve çıktı verisi |
| `Dataset` | Etiketli resim klasörünü okuma |
| `ModelTrainer` | Modeli eğitme, sınama, kaydetme |
| `ImageClassifier` | Modeli yükleme ve tahmin |
| `ImageFile` | Resim dosyasını okuma ve doğrulama |
| `PredictionRecord` | Bir dosyanın tahmin sonucu |
| `CsvExporter` | Sonuçları CSV dosyasına yazma |
| `MainForm` | Arayüz |

## Ekran Görüntüleri

**Ayçiçeği tahmini**

![Ayçiçeği tahmini](screenshots/aycicegi-tahmini.png)

Fotoğraf: [Guttorm Flatabø](https://www.flickr.com/photos/dittaeva/193874852/), CC BY 2.0

**Gül tahmini**

![Gül tahmini](screenshots/gul-tahmini.png)

Görsel: [Biodiversity Heritage Library](https://www.flickr.com/photos/biodivlibrary/17051448596/), CC BY 2.0

**Klasörden toplu tahmin**

![Klasörden toplu tahmin](screenshots/toplu-tahmin.png)

Fotoğraf: [Anantha V](https://www.flickr.com/photos/anantnv/18195689904/), CC BY 2.0

## Bilinen Sınırlamalar

- Model yalnızca üç kategoriyi bilir; çiçek olmayan bir resim için de bunlardan birini seçer.
- Küçük veri setiyle eğitildiği için doğruluk değeri 90 civarında resimlik bir sınama kümesine dayanır.
- Yalnızca JPG ve PNG desteklenir.
- Yeniden eğitilen model, depodaki modeli otomatik olarak değiştirmez.
