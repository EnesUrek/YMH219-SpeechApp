# Speech-to-Text & Text-to-Speech Uygulaması

> Nesne Tabanlı Programlama (YMH 219) — Ek Uygulama Ödevi

Ses ile metin arasında çift yönlü dönüşüm yapan bir Windows Forms uygulamasıdır. **Metinden Sese** bölümünde yazılan metin seçilen sesle okunur; **Sesten Metne** bölümünde mikrofondan alınan konuşma zaman damgasıyla metin alanına aktarılır. Konuşma tanıma motorları ortak bir `ISpeechRecognizer` arayüzü üzerinden kullanılır (polimorfizm).

## Kullanılan Teknolojiler

- C# / .NET 8 (net8.0-windows), Windows Forms
- **System.Speech** (NuGet) — `SpeechSynthesizer` (TTS) ve `SpeechRecognitionEngine` (Windows konuşma tanıma)
- **Vosk** (NuGet) — çevrimdışı Türkçe konuşma tanıma
- **NAudio** (NuGet) — mikrofondan 16 kHz ses alma

## Kurulum ve Çalıştırma

1. Depoyu klonlayın: `git clone https://github.com/EnesUrek/YMH219-SpeechApp.git`
2. `SpeechApp.sln` dosyasını Visual Studio 2022 (veya üstü) ile açın. **.NET 8 SDK** ve *.NET masaüstü geliştirme* iş yükü gereklidir.
3. NuGet paketleri ilk derlemede otomatik geri yüklenir (Restore).
4. `F5` ile çalıştırın. Komut satırından: `dotnet run --project SpeechApp`
5. **Türkçe konuşma tanıma için (Vosk):** https://alphacephei.com/vosk/models adresinden `vosk-model-small-tr-0.3` modelini indirin, zip'ten çıkarın ve uygulamadaki **Model Klasörü Seç** butonuyla seçin. (Yolda Türkçe karakter olmaması önerilir, örn. `C:\vosk-model-small-tr-0.3`.)
6. **Windows motoru için:** Ayarlar > Saat ve Dil > Konuşma bölümünden bir konuşma tanıma dili (örn. İngilizce-ABD) yüklü olmalıdır.

## Temel Özellikler

- TTS: **Oku**, **Duraklat / Devam Et**, **Durdur**, **Temizle**
- Yüklü seslerden ses seçimi ve hız ayarı (-10 … +10)
- STT: **Dinlemeyi Başlat**, **Durdur**, **Temizle**; tanınan metinler saat bilgisiyle listelenir
- İki tanıma motoru: Vosk (Türkçe, çevrimdışı) ve Windows System.Speech
- Mikrofon, model veya konuşma servisi bulunamadığında anlaşılır hata mesajları
- Aktif işlem göstergesi: HAZIR / ▶ OKUNUYOR / ❚❚ DURAKLATILDI / ● DİNLENİYOR
- Metinleri `.txt` dosyasına kaydetme

## Proje Yapısı (Sınıflar)

| Dosya / Sınıf | Görevi |
|---|---|
| `MainForm.cs` | Arayüz, buton olayları ve durum göstergesi |
| `TextToSpeechService.cs` | `SpeechSynthesizer` sarmalayıcısı (oku, duraklat, devam, durdur, ses/hız) |
| `ISpeechRecognizer.cs` | Konuşma tanıma motorları için ortak arayüz ve olay argümanı |
| `WindowsSpeechRecognizer.cs` | System.Speech ile dikte |
| `VoskSpeechRecognizer.cs` | Vosk + NAudio ile çevrimdışı tanıma |

## Ekran Görüntüleri

![Metinden sese okuma](screenshots/ekran1.png)

*Metinden sese okuma*

![Mikrofondan konuşma tanıma](screenshots/ekran2.png)

*Mikrofondan konuşma tanıma*

## Bilinen Sınırlamalar / Geliştirme Notları

- System.Speech'in Windows tanıyıcısı Türkçe desteklemez; Türkçe için Vosk motoru kullanılmalıdır.
- Windows'taki SAPI sesleri genellikle İngilizcedir; Türkçe metin İngilizce sesle okunduğunda telaffuz doğal olmayabilir.
- Vosk modeli boyutu nedeniyle depoya eklenmemiştir; ayrıca indirilmelidir.
- Uygulama yalnızca Windows'ta çalışır.

## Öğrenci

**Mahmut Enes Ürek** — Öğrenci No: **250541050**
