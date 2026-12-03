using System.Drawing.Imaging;
using ImageClassifierApp.Ml;

namespace ImageClassifierApp;

/// <summary>Arayüz: resim seçme, gösterme, tahmin sonucu ve model eğitimi.</summary>
public class MainForm : Form
{
    private const float LowConfidence = 0.6f;

    private readonly string _modelPath = Path.Combine(AppContext.BaseDirectory, "models", "model.zip");

    private readonly Button _selectButton = new() { Text = "Görüntü Seç", AutoSize = true, Enabled = false };
    private readonly Button _trainButton = new() { Text = "Modeli Eğit...", AutoSize = true };
    private readonly PictureBox _pictureBox = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black };
    private readonly ListBox _scoreList = new() { Dock = DockStyle.Right, Width = 220, IntegralHeight = false };
    private readonly Label _resultLabel = new()
    {
        Dock = DockStyle.Bottom, Height = 52, TextAlign = ContentAlignment.MiddleCenter,
        Font = new Font("Segoe UI", 14, FontStyle.Bold)
    };
    private readonly Label _statusLabel = new() { Dock = DockStyle.Bottom, Height = 28, TextAlign = ContentAlignment.MiddleLeft };

    private ImageClassifier? _classifier;
    private bool _training;

    public MainForm()
    {
        Text = "Görüntü Sınıflandırma (ML.NET)";
        ClientSize = new Size(820, 560);
        MinimumSize = new Size(640, 420);
        StartPosition = FormStartPosition.CenterScreen;

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        buttons.Controls.AddRange(new Control[] { _selectButton, _trainButton });

        // Dock sırası: son eklenen önce yerleşir
        Controls.Add(_pictureBox);
        Controls.Add(_scoreList);
        Controls.Add(_resultLabel);
        Controls.Add(buttons);
        Controls.Add(_statusLabel);

        _selectButton.Click += (_, _) => SelectImage();
        _trainButton.Click += async (_, _) => await TrainAsync();
        Shown += async (_, _) => await LoadModelAsync();
        FormClosing += (_, e) =>
        {
            if (!_training) return;
            e.Cancel = true;
            MessageBox.Show(this, "Eğitim sürüyor, bitmesini bekleyin.", Text);
        };
        FormClosed += (_, _) => _classifier?.Dispose();
    }

    private async Task LoadModelAsync()
    {
        _statusLabel.Text = "Model yükleniyor...";
        _selectButton.Enabled = _trainButton.Enabled = false;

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

        _selectButton.Enabled = _classifier != null;
        _trainButton.Enabled = true;
    }

    private void SelectImage()
    {
        using var dialog = new OpenFileDialog { Filter = "Resim dosyaları (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        ClassifyFile(dialog.FileName);
    }

    private void ClassifyFile(string path)
    {
        ClearResult();
        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            ShowImage(bytes);
            ShowScores(_classifier!.Predict(bytes));
            _statusLabel.Text = path;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidDataException)
        {
            ShowError("Dosya geçerli bir JPG veya PNG resmi değil.");
        }
        catch (Exception ex)
        {
            ShowError("Tahmin yapılamadı: " + ex.Message);
        }
    }

    private void ShowImage(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using Image image = Image.FromStream(stream); // geçersiz dosyada ArgumentException
        if (!image.RawFormat.Equals(ImageFormat.Jpeg) && !image.RawFormat.Equals(ImageFormat.Png))
            throw new InvalidDataException();

        _pictureBox.Image = new Bitmap(image);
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

        _training = true;
        _selectButton.Enabled = _trainButton.Enabled = false;
        var progress = new Progress<string>(message => { if (_training) _statusLabel.Text = message; });
        string folder = dialog.SelectedPath;

        try
        {
            // eğitim uzun sürdüğü için arayüz dışındaki bir iş parçacığında çalışır
            TrainingResult result = await Task.Run(() => new ModelTrainer().Train(folder, _modelPath, progress));
            _training = false;
            MessageBox.Show(this, $"Eğitim tamamlandı.\nResim: {result.ImageCount}, kategori: {result.CategoryCount}\n" +
                                  $"Sınama doğruluğu: %{result.Accuracy * 100:F1}", Text);
        }
        catch (Exception ex)
        {
            _training = false;
            ShowError("Eğitim yapılamadı: " + ex.Message);
        }

        ClearResult();
        await LoadModelAsync();
    }

    private void ShowError(string message) =>
        MessageBox.Show(this, message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
