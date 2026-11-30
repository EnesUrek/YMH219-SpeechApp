using System.Speech.Synthesis;

namespace SpeechApp;

/// <summary>
/// SpeechSynthesizer sınıfını sarmalayan metin okuma servisi.
/// Başlat / Duraklat / Devam / Durdur işlemlerini ve ses seçimini yönetir.
/// </summary>
public class TextToSpeechService : IDisposable
{
    private readonly SpeechSynthesizer _synth = new();

    /// <summary>Okuma durumu değiştiğinde (okunuyor, duraklatıldı, hazır) tetiklenir.</summary>
    public event EventHandler StateChanged;

    public TextToSpeechService()
    {
        _synth.SetOutputToDefaultAudioDevice();
        _synth.StateChanged += (s, e) => StateChanged?.Invoke(this, EventArgs.Empty);
        _synth.SpeakCompleted += (s, e) => StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public SynthesizerState State => _synth.State;

    public int Rate
    {
        get => _synth.Rate;
        set => _synth.Rate = Math.Clamp(value, -10, 10);
    }

    public int Volume
    {
        get => _synth.Volume;
        set => _synth.Volume = Math.Clamp(value, 0, 100);
    }

    public List<string> GetVoiceNames()
    {
        return _synth.GetInstalledVoices()
                     .Where(v => v.Enabled)
                     .Select(v => v.VoiceInfo.Name)
                     .ToList();
    }

    public string CurrentVoice => _synth.Voice?.Name;

    public void SelectVoice(string name)
    {
        _synth.SelectVoice(name);
    }

    public void Speak(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Okunacak metin boş olamaz.");

        Stop();
        _synth.SpeakAsync(text);
    }

    public void Pause()
    {
        if (_synth.State == SynthesizerState.Speaking) _synth.Pause();
    }

    public void Resume()
    {
        if (_synth.State == SynthesizerState.Paused) _synth.Resume();
    }

    public void Stop()
    {
        // Duraklatılmış konuşma iptal edilmeden önce devam ettirilmelidir,
        // aksi halde sentezleyici duraklatılmış durumda kalır.
        if (_synth.State == SynthesizerState.Paused) _synth.Resume();
        _synth.SpeakAsyncCancelAll();
    }

    public void Dispose()
    {
        Stop();
        _synth.Dispose();
    }
}
