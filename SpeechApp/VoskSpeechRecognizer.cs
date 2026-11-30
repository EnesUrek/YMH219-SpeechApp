using System.Text.Json;
using NAudio.Wave;
using Vosk;

namespace SpeechApp;

/// <summary>
/// Vosk kütüphanesi ile çevrimdışı konuşma tanıma. Türkçe model ile çalışır
/// (örn. vosk-model-small-tr-0.3). Mikrofon sesi NAudio ile 16 kHz mono alınır.
/// </summary>
public class VoskSpeechRecognizer : ISpeechRecognizer
{
    private const int SampleRate = 16000;

    private readonly object _sync = new();
    private Model _model;
    private string _loadedModelPath;
    private VoskRecognizer _recognizer;
    private WaveInEvent _waveIn;

    public string ModelPath { get; set; }
    public string Name => "Vosk (Türkçe, çevrimdışı)";
    public bool IsListening { get; private set; }
    public string LanguageInfo => "Vosk modeli: " + (string.IsNullOrEmpty(ModelPath) ? "-" : Path.GetFileName(ModelPath));

    public event EventHandler<RecognizedTextEventArgs> TextRecognized;
    public event EventHandler<string> ErrorOccurred;

    public VoskSpeechRecognizer(string modelPath)
    {
        ModelPath = modelPath;
    }

    public void Start()
    {
        if (IsListening) return;

        if (!IsValidModelFolder(ModelPath))
        {
            throw new DirectoryNotFoundException(
                "Vosk model klasörü bulunamadı veya geçersiz:\n" + ModelPath +
                "\n\nhttps://alphacephei.com/vosk/models adresinden 'vosk-model-small-tr-0.3' modelini indirip " +
                "zip'ten çıkarın ('Tümünü ayıkla') ve içinde final.mdl dosyası bulunan klasörü 'Model Klasörü Seç' ile seçin.");
        }

        if (WaveInEvent.DeviceCount == 0)
        {
            throw new InvalidOperationException("Mikrofon bulunamadı. Lütfen bir mikrofon bağlayın.");
        }

        global::Vosk.Vosk.SetLogLevel(-1);
        if (_model == null || _loadedModelPath != ModelPath)
        {
            _model?.Dispose();
            _model = new Model(ModelPath);
            _loadedModelPath = ModelPath;
        }

        lock (_sync)
        {
            _recognizer = new VoskRecognizer(_model, SampleRate);
        }

        _waveIn = new WaveInEvent
        {
            WaveFormat = new WaveFormat(SampleRate, 16, 1),
            BufferMilliseconds = 100
        };
        _waveIn.DataAvailable += WaveIn_DataAvailable;
        _waveIn.RecordingStopped += WaveIn_RecordingStopped;

        try
        {
            _waveIn.StartRecording();
        }
        catch (Exception ex)
        {
            _waveIn.Dispose();
            _waveIn = null;
            throw new InvalidOperationException("Mikrofon açılamadı: " + ex.Message);
        }

        IsListening = true;
    }

    private void WaveIn_DataAvailable(object sender, WaveInEventArgs e)
    {
        string json = null;
        lock (_sync)
        {
            if (_recognizer == null) return;
            if (_recognizer.AcceptWaveform(e.Buffer, e.BytesRecorded))
            {
                json = _recognizer.Result();
            }
        }
        if (json != null) RaiseFromJson(json);
    }

    private void WaveIn_RecordingStopped(object sender, StoppedEventArgs e)
    {
        if (e.Exception != null)
        {
            ErrorOccurred?.Invoke(this, "Mikrofon kaydı durdu: " + e.Exception.Message);
        }
    }

    public void Stop()
    {
        if (!IsListening) return;
        IsListening = false;

        _waveIn.DataAvailable -= WaveIn_DataAvailable;
        _waveIn.StopRecording();
        _waveIn.Dispose();
        _waveIn = null;

        string json;
        lock (_sync)
        {
            json = _recognizer.FinalResult();
            _recognizer.Dispose();
            _recognizer = null;
        }
        RaiseFromJson(json);
    }

    /// <summary>Vosk'un {"text" : "..."} biçimindeki JSON sonucunu çözer.</summary>
    private void RaiseFromJson(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("text", out var textElement))
            {
                string text = textElement.GetString();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    TextRecognized?.Invoke(this, new RecognizedTextEventArgs(text, -1));
                }
            }
        }
        catch (JsonException)
        {
            // Beklenmeyen biçim: yok sayılır.
        }
    }

    private static bool IsValidModelFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) return false;

        // Yeni modellerde am/ ve conf/ klasörleri bulunur; eski modellerde (örn. vosk-model-small-tr-0.3)
        // final.mdl, HCLr.fst gibi dosyalar doğrudan model klasöründedir. İki yapı da desteklenir.
        return Directory.Exists(Path.Combine(path, "am"))
               || File.Exists(Path.Combine(path, "conf", "model.conf"))
               || File.Exists(Path.Combine(path, "final.mdl"));
    }

    public void Dispose()
    {
        Stop();
        _model?.Dispose();
        _model = null;
    }
}
