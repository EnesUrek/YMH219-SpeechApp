using System.Globalization;
using System.Speech.Recognition;

namespace SpeechApp;

/// <summary>
/// Windows'un yerleşik konuşma tanıma motoru (System.Speech) ile dikte.
/// Not: Bu motor yalnızca Windows'ta yüklü dillerde çalışır (genellikle en-US).
/// </summary>
public class WindowsSpeechRecognizer : ISpeechRecognizer
{
    private SpeechRecognitionEngine _engine;

    public string Name => "Windows Konuşma Tanıma (System.Speech)";
    public bool IsListening { get; private set; }
    public string LanguageInfo { get; private set; } = "-";

    public event EventHandler<RecognizedTextEventArgs> TextRecognized;
    public event EventHandler<string> ErrorOccurred;

    public void Start()
    {
        if (IsListening) return;

        var recognizers = SpeechRecognitionEngine.InstalledRecognizers();
        if (recognizers.Count == 0)
        {
            throw new InvalidOperationException(
                "Bilgisayarda yüklü bir Windows konuşma tanıyıcısı bulunamadı.\n" +
                "Ayarlar > Saat ve Dil > Konuşma bölümünden İngilizce (ABD) konuşma paketini " +
                "yükleyebilir veya 'Vosk (Türkçe, çevrimdışı)' motorunu seçebilirsiniz.");
        }

        RecognizerInfo info =
            recognizers.FirstOrDefault(r => r.Culture.Name == CultureInfo.CurrentUICulture.Name) ??
            recognizers.FirstOrDefault(r => r.Culture.Name == "en-US") ??
            recognizers[0];

        _engine = new SpeechRecognitionEngine(info);
        _engine.LoadGrammar(new DictationGrammar());

        try
        {
            _engine.SetInputToDefaultAudioDevice();
        }
        catch (InvalidOperationException)
        {
            _engine.Dispose();
            _engine = null;
            throw new InvalidOperationException("Mikrofon bulunamadı veya erişilemiyor. Mikrofonun bağlı ve izinli olduğunu kontrol edin.");
        }

        _engine.SpeechRecognized += Engine_SpeechRecognized;
        _engine.RecognizeCompleted += Engine_RecognizeCompleted;
        _engine.RecognizeAsync(RecognizeMode.Multiple);

        LanguageInfo = info.Culture.Name;
        IsListening = true;
    }

    private void Engine_SpeechRecognized(object sender, SpeechRecognizedEventArgs e)
    {
        TextRecognized?.Invoke(this, new RecognizedTextEventArgs(e.Result.Text, e.Result.Confidence));
    }

    private void Engine_RecognizeCompleted(object sender, RecognizeCompletedEventArgs e)
    {
        if (e.Error != null)
        {
            ErrorOccurred?.Invoke(this, "Konuşma tanıma hatası: " + e.Error.Message);
        }
    }

    public void Stop()
    {
        if (!IsListening) return;
        IsListening = false;
        try
        {
            _engine.SpeechRecognized -= Engine_SpeechRecognized;
            _engine.RecognizeAsyncCancel();
            _engine.Dispose();
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, "Durdurma sırasında hata: " + ex.Message);
        }
        _engine = null;
    }

    public void Dispose() => Stop();
}
