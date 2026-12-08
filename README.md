# Çok Dilli Çeviri

YMH 219 Nesne Tabanlı Programlama dersi için hazırlanmış bir Windows Forms uygulaması. Kaynak ve hedef dil seçildiğinde metni MyMemory API'ye gönderir ve çeviriyi aynı ekranda gösterir. Uygulama arayüzü İngilizcedir.

**Öğrenci:** Ayham Nawaf Hammoud · **Öğrenci numarası:** 240541613

## Kurulum ve çalıştırma

Windows ve .NET 10 SDK gerekir. Uygulamayı Visual Studio'da açmak için .NET 10 desteği ve **.NET masaüstü geliştirme** iş yükü kurulu olmalıdır.

1. Bu depoyu klonlayın veya GitHub'dan ZIP olarak indirin.
2. `YMH219-Translator.sln` dosyasını açın.
3. Başlangıç projesi olarak `Translator.App` projesini seçin ve **F5** tuşuna basın.

Komut satırından çalıştırmak için depo klasöründe:

```powershell
dotnet run --project src/Translator.App
```

## Özellikler

- Arapça, Almanca, İngilizce, İspanyolca, Fransızca, İtalyanca ve Türkçe arasından kaynak ve hedef dil seçimi.
- Çeviri sürerken arayüzün kullanılabilir kalması ve işlem durumunun gösterilmesi.
- Dilleri değiştirme, sonucu panoya kopyalama ve Arapça metinlerde sağdan sola yazım.
- Boş metin, aynı dil, metin sınırı ve bağlantı hataları için ekranda geri bildirim.

## Teknolojiler ve proje yapısı

| Proje | Sorumluluk |
| --- | --- |
| `Translator.App` | Windows Forms ekranı, girdi ve işlem durumu |
| `Translator.Core` | Girdi kontrolü, `HttpClient` ile asenkron istek ve `System.Text.Json` ile yanıt okuma |
| `Translator.Tests` | HTTP yanıtlarını taklit ederek çeviri servisini sınayan konsol testleri |

C# ve .NET 10 kullanıldı. Ek NuGet paketi gerekmez. MyMemory'nin anahtar gerektirmeyen sorgu uç noktası kullanılır.

## Ekran görüntüleri

**İngilizceden Türkçeye başarılı çeviri**

![İngilizce arayüzde kaynak metin ve Türkçe çeviri](docs/translation.png)

**Bağlantı hatası benzetiminde gösterilen uyarı**

![İngilizce bağlantı hatası mesajı ve açık kalan çeviri penceresi](docs/connection-error.png)

## Testler

```powershell
dotnet build -c Release
dotnet run --project tests/Translator.Tests -c Release
```

Otomatik testler başarılı yanıtı, URL kodlamasını, giriş doğrulamasını, ağ hatasını, zaman aşımını, servis kotasını, bozuk yanıtı ve iptali kapsar. Arayüzü denemek için İngilizceden Türkçeye **Good morning!** yazıp **Translate** düğmesine basın. Ardından internet bağlantısı yokken aynı isteği tekrarlayın ve uygulamanın uyarı gösterip açık kaldığını kontrol edin.

## Bilinen sınırlamalar

- Çeviri internet bağlantısı gerektirir. Metin çeviri için MyMemory servisine gönderilir.
- Tek istekte en fazla 500 UTF-8 baytı gönderilebilir. Türkçe ve Arapça karakterler birden fazla bayt tutabilir.
- Ücretsiz servisin kullanım kotası vardır. Çevirinin doğruluğu metne ve seçilen dil çiftine göre değişebilir.
