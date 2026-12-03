using ImageClassifierApp.Ml;

namespace ImageClassifierApp;

/// <summary>Arayüz: resim seçme, gösterme, tahmin sonucu ve model eğitimi.</summary>
public class MainForm : Form
{
    private const float LowConfidence = 0.6f;

    private readonly string _modelPath = Path.Combine(AppContext.BaseDirectory, "models", "model.zip");

    private readonly Button _selectButton = new() { Text = "Görüntü Seç", AutoSize = true, Enabled = false };
    private readonly Button _trainButton = new() { Text = "Modeli Eğit...", AutoSize = true };
    private readonly Button _folderButton = new() { Text = "Klasör Tahmini", AutoSize = true, Enabled = false };
    private readonly Button _saveButton = new() { Text = "Sonuçları Kaydet (CSV)", AutoSize = true, Enabled = false };
    private readonly List<PredictionRecord> _records = new(); // yapılan tüm tahminler
    private readonly ListView _recordList = new()
    {
        Dock = DockStyle.Bottom, Height = 150, View = View.Details, FullRowSelect = true, MultiSelect = false
    };
    private readonly PictureBox _pictureBox = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black };
    private readonly ListBox _scoreList = new() { Dock = DockStyle.Right, Width = 220, IntegralHeight = false };
    private readonly Label _resultLabel = new()
    {
        Dock = DockStyle.Bottom, Height = 52, TextAlign = ContentAlignment.MiddleCenter,
        Font = new Font("Segoe UI", 14, FontStyle.Bold)
    };
    private readonly Label _statusLabel = new() { Dock = DockStyle.Bottom, Height = 28, TextAlign = ContentAlignment.MiddleLeft };

    private ImageClassifier? _classifier;
    private bool _busy; // eğitim veya toplu tahmin sürüyor

    public MainForm()
    {
        Text = "Görüntü Sınıflandırma (ML.NET)";
        ClientSize = new Size(860, 700);
        MinimumSize = new Size(700, 560);
        StartPosition = FormStartPosition.CenterScreen;

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        buttons.Controls.AddRange(new Control[] { _selectButton, _folderButton, _saveButton, _trainButton });

        // Dock sırası: son eklenen önce yerleşir
        Controls.Add(_pictureBox);
        Controls.Add(_scoreList);
        Controls.Add(_resultLabel);
        Controls.Add(_recordList);
        Controls.Add(buttons);
        Controls.Add(_statusLabel);

        _recordList.Columns.Add("Dosya", 420);
        _recordList.Columns.Add("Tahmin", 150);
        _recordList.Columns.Add("Güven", 90);
        _selectButton.Click += (_, _) => SelectImage();
        _folderButton.Click += async (_, _) => await ClassifyFolderAsync();
        _saveButton.Click += (_, _) => SaveResults();
        _recordList.SelectedIndexChanged += (_, _) => ShowSelectedRecord();
        _trainButton.Click += async (_, _) => await TrainAsync();
        Shown += async (_, _) => await LoadModelAsync();
        FormClosing += (_, e) =>
        {
            if (!_busy) return;
            e.Cancel = true;
            MessageBox.Show(this, "İşlem sürüyor, bitmesini bekleyin.", Text);
        };
        FormClosed += (_, _) => _classifier?.Dispose();
    }

    private async Task LoadModelAsync()
    {
        _statusLabel.Text = "Model yükleniyor...";
        SetBusy(true);

        try
        {
            ImageClassifier loaded = await Task.Run(() => new ImageClassifier(_modelPath));
            _classifier?.Dispose();
            _classifier = loaded;
            _statusLabel.Text = "Model hazır. Kategoriler: " + string.Join(", ", loaded.Labels);
        }
        catch (Exception ex)
        {
            _statusLabel.Text = "Model yüklenemedi.";
            ShowError("Model yüklenemedi: " + ex.Message);
        }

        SetBusy(false);
    }

    private void SetBusy(bool busy)
    {
        _selectButton.Enabled = _folderButton.Enabled = !busy && _classifier != null;
        _saveButton.Enabled = !busy && _records.Count > 0;
        _trainButton.Enabled = !busy;
        _recordList.Enabled = !busy;
    }

    private void SelectImage()
    {
        using var dialog = new OpenFileDialog { Filter = "Resim dosyaları (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        ClassifyFile(dialog.FileName);
    }

    private void ClassifyFile(string path)
    {
        if (!Preview(path, out ClassScore? best)) return;

        AddRecord(new PredictionRecord(path, best!.Label, best.Probability));
        _saveButton.Enabled = true;
    }

    /// <summary>Resmi ve tüm sınıf skorlarını gösterir; başarısızsa hata bildirir.</summary>
    private bool Preview(string path, out ClassScore? best)
    {
        best = null;
        ClearResult();
        try
        {
            byte[] bytes = ImageFile.Read(path);
            ShowImage(bytes);
            List<ClassScore> scores = _classifier!.Predict(bytes);
            ShowScores(scores);
            _statusLabel.Text = path;
            best = scores[0];
            return true;
        }
        catch (InvalidDataException ex)
        {
            ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            ShowError("Tahmin yapılamadı: " + ex.Message);
        }

        return false;
    }

    private void ShowImage(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using Image image = Image.FromStream(stream);
        _pictureBox.Image = new Bitmap(image);
    }

    private async Task ClassifyFolderAsync()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Tahmin edilecek resimlerin klasörünü seçin (alt klasörler dahil)",
            UseDescriptionForTitle = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        await ClassifyFolderAsync(dialog.SelectedPath);
    }

    private async Task ClassifyFolderAsync(string folder)
    {
        string[] files;
        try
        {
            files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Where(Dataset.IsSupported).ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("Klasör okunamadı: " + ex.Message);
            return;
        }

        if (files.Length == 0)
        {
            ShowError("Klasörde JPG veya PNG resim bulunamadı.");
            return;
        }

        _busy = true;
        SetBusy(true);
        ImageClassifier classifier = _classifier!;
        int failed = 0;

        // tahminler sırayla arka planda yapılır, liste her sonuçta güncellenir
        for (int i = 0; i < files.Length; i++)
        {
            string file = files[i];
            PredictionRecord record = await Task.Run(() => PredictionRecord.Create(classifier, file));
            if (!record.Succeeded) failed++;
            AddRecord(record);
            _statusLabel.Text = $"Toplu tahmin: {i + 1}/{files.Length}";
        }

        _busy = false;
        SetBusy(false);
        _statusLabel.Text = $"Toplu tahmin bitti: {files.Length} dosya, {failed} hatalı.";
    }

    private void AddRecord(PredictionRecord record)
    {
        _records.Add(record);

        var item = new ListViewItem(Path.GetFileName(record.FilePath)) { Tag = record };
        item.SubItems.Add(record.Succeeded ? record.Label : "okunamadı");
        item.SubItems.Add(record.Succeeded ? $"%{record.Probability * 100:F1}" : "-");
        _recordList.Items.Add(item);
        item.EnsureVisible();
    }

    private void ShowSelectedRecord()
    {
        if (_recordList.SelectedItems.Count == 0) return;

        if (_recordList.SelectedItems[0].Tag is PredictionRecord record && _classifier != null)
            Preview(record.FilePath, out _);
    }

    private void SaveResults()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "CSV dosyası (*.csv)|*.csv",
            FileName = $"tahminler-{DateTime.Now:yyyyMMdd-HHmmss}.csv"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            CsvExporter.Save(_records, dialog.FileName);
            _statusLabel.Text = $"{_records.Count} sonuç kaydedildi: {dialog.FileName}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("Dosya yazılamadı: " + ex.Message);
        }
    }

    private void ShowScores(List<ClassScore> scores)
    {
        ClassScore best = scores[0];
        _resultLabel.Text = $"Tahmin: {best.Label}  (%{best.Probability * 100:F1})" +
                            (best.Probability < LowConfidence ? "  - emin değil" : "");

        foreach (ClassScore score in scores)
            _scoreList.Items.Add($"{score.Label}: %{score.Probability * 100:F1}");
    }

    private void ClearResult()
    {
        Image? old = _pictureBox.Image;
        _pictureBox.Image = null;
        old?.Dispose();
        _resultLabel.Text = "";
        _scoreList.Items.Clear();
    }

    private async Task TrainAsync()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Her alt klasörü bir kategori olan veri seti klasörünü seçin",
            UseDescriptionForTitle = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        _busy = true;
        SetBusy(true);
        var progress = new Progress<string>(message => { if (_busy) _statusLabel.Text = message; });
        string folder = dialog.SelectedPath;

        try
        {
            // eğitim uzun sürdüğü için arayüz dışındaki bir iş parçacığında çalışır
            TrainingResult result = await Task.Run(() => new ModelTrainer().Train(folder, _modelPath, progress));
            _busy = false;
            MessageBox.Show(this, $"Eğitim tamamlandı.\nResim: {result.ImageCount}, kategori: {result.CategoryCount}\n" +
                                  $"Sınama doğruluğu: %{result.Accuracy * 100:F1}", Text);
        }
        catch (Exception ex)
        {
            _busy = false;
            ShowError("Eğitim yapılamadı: " + ex.Message);
        }

        ClearResult();
        await LoadModelAsync();
    }

    private void ShowError(string message) =>
        MessageBox.Show(this, message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
