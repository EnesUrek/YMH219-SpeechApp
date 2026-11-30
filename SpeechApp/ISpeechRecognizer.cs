namespace SpeechApp;

/// <summary>Tanınan metin bilgisini taşıyan olay argümanı.</summary>
public class RecognizedTextEventArgs : EventArgs
{
    public string Text { get; }
    public float Confidence { get; }     // 0..1, bilinmiyorsa -1
    public DateTime Time { get; }

    public RecognizedTextEventArgs(string text, float confidence)
    {
        Text = text;
        Confidence = confidence;
        Time = DateTime.Now;
    }
}

/// <summary>
/// Konuşma tanıma motorları için ortak arayüz. Form, hangi motorun
/// kullanıldığını bilmeden bu arayüz üzerinden çalışır (polimorfizm).
/// </summary>
public interface ISpeechRecognizer : IDisposable
{
    string Name { get; }
    bool IsListening { get; }
    string LanguageInfo { get; }

    event EventHandler<RecognizedTextEventArgs> TextRecognized;
    event EventHandler<string> ErrorOccurred;

    /// <summary>Mikrofonu açar ve dinlemeye başlar. Hata durumunda anlaşılır mesajla istisna fırlatır.</summary>
    void Start();

    void Stop();
}
