using System.Speech.Synthesis;
using System.Text;

namespace SpeechApp;

/// <summary>
/// Sol tarafta Metinden Sese (TTS), sağ tarafta Sesten Metne (STT) bölümü bulunan ana pencere.
/// </summary>
public class MainForm : Form
{
    private TextToSpeechService _tts;
    private readonly List<ISpeechRecognizer> _recognizers = new();
    private VoskSpeechRecognizer _voskRecognizer;
    private ISpeechRecognizer _activeRecognizer;

    // TTS kontrolleri
    private RichTextBox rtbTts;
    private ComboBox cmbVoice;
    private TrackBar trkRate;
    private Label lblRateValue;
    private Button btnSpeak, btnPause, btnStopTts, btnClearTts, btnSaveTts;

    // STT kontrolleri
    private ComboBox cmbEngine;
    private Button btnModel;
    private Label lblModelPath;
    private RichTextBox rtbStt;
    private Button btnListen, btnStopListen, btnClearStt, btnSaveStt;

    // Durum çubuğu
    private Label lblActive;
    private Label lblDetail;

    public MainForm()
    {
        BuildUi();
        InitTextToSpeech();
        InitRecognizers();
        UpdateUi();
    }

    // =====================================================================
    // Arayüz
    // =====================================================================

    private void BuildUi()
    {
        Text = "Speech-to-Text & Text-to-Speech - YMH219";
        ClientSize = new Size(960, 560);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10F);

        // ---------- TTS bölümü ----------
        var grpTts = new GroupBox { Text = "Metinden Sese (Text-to-Speech)", Location = new Point(12, 10), Size = new Size(460, 480) };

        rtbTts = new RichTextBox { Location = new Point(12, 28), Size = new Size(436, 250), Text = "Merhaba! Bu metin Text-to-Speech ile okunacak." };

        var lblVoice = new Label { Text = "Ses:", Location = new Point(12, 293), AutoSize = true };
        cmbVoice = new ComboBox { Location = new Point(60, 290), Size = new Size(388, 25), DropDownStyle = ComboBoxStyle.DropDownList };
        cmbVoice.SelectedIndexChanged += CmbVoice_SelectedIndexChanged;

        var lblRate = new Label { Text = "Hız:", Location = new Point(12, 333), AutoSize = true };
        trkRate = new TrackBar { Location = new Point(60, 325), Size = new Size(320, 45), Minimum = -10, Maximum = 10, Value = 0, TickFrequency = 2 };
        trkRate.ValueChanged += (s, e) =>
        {
            lblRateValue.Text = trkRate.Value.ToString();
            if (_tts != null) _tts.Rate = trkRate.Value;
        };
        lblRateValue = new Label { Text = "0", Location = new Point(390, 333), AutoSize = true };

        btnSpeak = MakeButton("Oku", 12, 380, 105, BtnSpeak_Click);
        btnPause = MakeButton("Duraklat", 122, 380, 105, BtnPause_Click);
        btnStopTts = MakeButton("Durdur", 232, 380, 105, (s, e) => _tts?.Stop());
        btnClearTts = MakeButton("Temizle", 342, 380, 106, (s, e) => rtbTts.Clear());
        btnSaveTts = MakeButton("Metni TXT Kaydet", 12, 425, 160, (s, e) => SaveText(rtbTts.Text, "tts_metin"));

        grpTts.Controls.AddRange(new Control[] { rtbTts, lblVoice, cmbVoice, lblRate, trkRate, lblRateValue,
                                                 btnSpeak, btnPause, btnStopTts, btnClearTts, btnSaveTts });

        // ---------- STT bölümü ----------
        var grpStt = new GroupBox { Text = "Sesten Metne (Speech-to-Text)", Location = new Point(488, 10), Size = new Size(460, 480) };

        var lblEngine = new Label { Text = "Motor:", Location = new Point(12, 31), AutoSize = true };
        cmbEngine = new ComboBox { Location = new Point(70, 28), Size = new Size(378, 25), DropDownStyle = ComboBoxStyle.DropDownList };
        cmbEngine.SelectedIndexChanged += (s, e) => UpdateUi();

        btnModel = MakeButton("Model Klasörü Seç", 12, 62, 160, BtnModel_Click);
        lblModelPath = new Label { Location = new Point(180, 68), Size = new Size(268, 22), AutoEllipsis = true, ForeColor = Color.DimGray };

        rtbStt = new RichTextBox { Location = new Point(12, 100), Size = new Size(436, 270), ReadOnly = true, BackColor = Color.White };

        btnListen = MakeButton("Dinlemeyi Başlat", 12, 380, 150, BtnListen_Click);
        btnStopListen = MakeButton("Durdur", 167, 380, 90, (s, e) => StopListening());
        btnClearStt = MakeButton("Temizle", 262, 380, 90, (s, e) => rtbStt.Clear());
        btnSaveStt = MakeButton("TXT Kaydet", 357, 380, 91, (s, e) => SaveText(rtbStt.Text, "stt_sonuc"));

        grpStt.Controls.AddRange(new Control[] { lblEngine, cmbEngine, btnModel, lblModelPath, rtbStt,
                                                 btnListen, btnStopListen, btnClearStt, btnSaveStt });

        // ---------- Durum alanı ----------
        lblActive = new Label
        {
            Location = new Point(12, 505),
            Size = new Size(260, 40),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = Color.White
        };
        lblDetail = new Label { Location = new Point(285, 505), Size = new Size(663, 40), TextAlign = ContentAlignment.MiddleLeft };

        Controls.AddRange(new Control[] { grpTts, grpStt, lblActive, lblDetail });
    }

    private static Button MakeButton(string text, int x, int y, int width, EventHandler onClick)
    {
        var button = new Button { Text = text, Location = new Point(x, y), Size = new Size(width, 34) };
        button.Click += onClick;
        return button;
    }

    // =====================================================================
    // Text-to-Speech
    // =====================================================================

    private void InitTextToSpeech()
    {
        try
        {
            _tts = new TextToSpeechService();
            _tts.StateChanged += (s, e) => RunOnUi(UpdateUi);

            foreach (string voice in _tts.GetVoiceNames())
            {
                cmbVoice.Items.Add(voice);
            }

            if (cmbVoice.Items.Count == 0)
            {
                ShowError("Bilgisayarda yüklü bir okuma sesi bulunamadı.");
            }
            else
            {
                int index = cmbVoice.Items.IndexOf(_tts.CurrentVoice);
                cmbVoice.SelectedIndex = index >= 0 ? index : 0;
            }
        }
        catch (Exception ex)
        {
            _tts = null;
            ShowError("Metin okuma servisi başlatılamadı (ses çıkış aygıtını kontrol edin):\n" + ex.Message);
        }
    }

    private void CmbVoice_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (_tts == null || cmbVoice.SelectedItem == null) return;
        try
        {
            _tts.SelectVoice(cmbVoice.SelectedItem.ToString());
        }
        catch (Exception ex)
        {
            ShowError("Ses seçilemedi: " + ex.Message);
        }
    }

    private void BtnSpeak_Click(object sender, EventArgs e)
    {
        if (_tts == null) return;
        if (string.IsNullOrWhiteSpace(rtbTts.Text))
        {
            MessageBox.Show("Lütfen okunacak bir metin yazın.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try
        {
            _tts.Speak(rtbTts.Text);
        }
        catch (Exception ex)
        {
            ShowError("Metin okunamadı: " + ex.Message);
        }
    }

    private void BtnPause_Click(object sender, EventArgs e)
    {
        if (_tts == null) return;
        if (_tts.State == SynthesizerState.Paused) _tts.Resume();
        else _tts.Pause();
    }

    // =====================================================================
    // Speech-to-Text
    // =====================================================================

    private void InitRecognizers()
    {
        string defaultModelPath = Path.Combine(AppContext.BaseDirectory, "model");
        _voskRecognizer = new VoskSpeechRecognizer(defaultModelPath);

        _recognizers.Add(_voskRecognizer);
        _recognizers.Add(new WindowsSpeechRecognizer());

        foreach (var recognizer in _recognizers)
        {
            recognizer.TextRecognized += Recognizer_TextRecognized;
            recognizer.ErrorOccurred += (s, message) => RunOnUi(() =>
            {
                ShowError(message);
                StopListening();
            });
            cmbEngine.Items.Add(recognizer.Name);
        }

        cmbEngine.SelectedIndex = 0;
        lblModelPath.Text = defaultModelPath;
    }

    private ISpeechRecognizer SelectedRecognizer =>
        cmbEngine.SelectedIndex >= 0 ? _recognizers[cmbEngine.SelectedIndex] : null;

    private void BtnModel_Click(object sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog { Description = "Vosk model klasörünü seçin (içinde final.mdl dosyası veya 'am' klasörü olmalı)" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _voskRecognizer.ModelPath = dialog.SelectedPath;
            lblModelPath.Text = dialog.SelectedPath;
        }
    }

    private void BtnListen_Click(object sender, EventArgs e)
    {
        var recognizer = SelectedRecognizer;
        if (recognizer == null) return;

        try
        {
            Cursor = Cursors.WaitCursor;   // Vosk modelinin ilk yüklenmesi birkaç saniye sürebilir
            recognizer.Start();
            _activeRecognizer = recognizer;
            AppendStt($"--- Dinleme başladı ({recognizer.LanguageInfo}) ---", Color.Gray);
        }
        catch (Exception ex)
        {
            ShowError("Konuşma tanıma başlatılamadı:\n" + ex.Message);
        }
        finally
        {
            Cursor = Cursors.Default;
            UpdateUi();
        }
    }

    private void StopListening()
    {
        if (_activeRecognizer == null) return;
        try
        {
            _activeRecognizer.Stop();
        }
        catch (Exception ex)
        {
            ShowError("Dinleme durdurulurken hata: " + ex.Message);
        }
        _activeRecognizer = null;
        AppendStt("--- Dinleme durduruldu ---", Color.Gray);
        UpdateUi();
    }

    private void Recognizer_TextRecognized(object sender, RecognizedTextEventArgs e)
    {
        RunOnUi(() =>
        {
            string confidence = e.Confidence >= 0 ? $"  (güven: %{e.Confidence * 100:0})" : "";
            AppendStt($"[{e.Time:HH:mm:ss}] {e.Text}{confidence}", Color.Black);
        });
    }

    private void AppendStt(string line, Color color)
    {
        rtbStt.SelectionStart = rtbStt.TextLength;
        rtbStt.SelectionColor = color;
        rtbStt.AppendText(line + Environment.NewLine);
        rtbStt.ScrollToCaret();
    }

    // =====================================================================
    // Ortak yardımcılar
    // =====================================================================

    private void UpdateUi()
    {
        bool ttsReady = _tts != null;
        SynthesizerState ttsState = ttsReady ? _tts.State : SynthesizerState.Ready;
        bool listening = _activeRecognizer != null && _activeRecognizer.IsListening;

        btnSpeak.Enabled = ttsReady;
        btnPause.Enabled = ttsReady && ttsState != SynthesizerState.Ready;
        btnPause.Text = ttsState == SynthesizerState.Paused ? "Devam Et" : "Duraklat";
        btnStopTts.Enabled = ttsReady && ttsState != SynthesizerState.Ready;

        btnListen.Enabled = !listening;
        btnStopListen.Enabled = listening;
        cmbEngine.Enabled = !listening;
        btnModel.Visible = lblModelPath.Visible = SelectedRecognizer is VoskSpeechRecognizer;
        btnModel.Enabled = !listening;

        // Aktif işlem göstergesi
        if (listening)
        {
            SetActive("● DİNLENİYOR", Color.FromArgb(200, 40, 40), $"Mikrofon açık - {_activeRecognizer.Name}");
        }
        else if (ttsState == SynthesizerState.Speaking)
        {
            SetActive("▶ OKUNUYOR", Color.FromArgb(30, 120, 200), "Metin sesli okunuyor - " + cmbVoice.SelectedItem);
        }
        else if (ttsState == SynthesizerState.Paused)
        {
            SetActive("❚❚ DURAKLATILDI", Color.DarkOrange, "Okuma duraklatıldı.");
        }
        else
        {
            SetActive("HAZIR", Color.SeaGreen, "Aktif bir işlem yok.");
        }
    }

    private void SetActive(string text, Color color, string detail)
    {
        lblActive.Text = text;
        lblActive.BackColor = color;
        lblDetail.Text = detail;
    }

    private void SaveText(string text, string defaultName)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            MessageBox.Show("Kaydedilecek metin yok.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "Metin dosyası (*.txt)|*.txt",
            FileName = $"{defaultName}_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            File.WriteAllText(dialog.FileName, text, Encoding.UTF8);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("Dosya kaydedilemedi: " + ex.Message);
        }
    }

    /// <summary>Arka plan iş parçacığından gelen olayları arayüz iş parçacığına taşır.</summary>
    private void RunOnUi(Action action)
    {
        if (IsDisposed) return;
        if (InvokeRequired) BeginInvoke(action);
        else action();
    }

    private void ShowError(string message)
    {
        MessageBox.Show(this, message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        foreach (var recognizer in _recognizers)
        {
            try { recognizer.Dispose(); } catch { /* kapanışta yok sayılır */ }
        }
        _tts?.Dispose();
        base.OnFormClosing(e);
    }
}
