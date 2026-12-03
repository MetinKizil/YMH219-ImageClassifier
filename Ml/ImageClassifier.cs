using Microsoft.ML;
using Microsoft.ML.Data;

namespace ImageClassifierApp.Ml;

/// <summary>Bir sınıf ve ona verilen olasılık (0-1).</summary>
public record ClassScore(string Label, float Probability);

/// <summary>Eğitilmiş modeli yükler ve bir resim için tahmin üretir.</summary>
public sealed class ImageClassifier : IDisposable
{
    private readonly PredictionEngine<ModelInput, ModelOutput> _engine;
    private readonly string[] _labels;

    public IReadOnlyList<string> Labels => _labels;

    public ImageClassifier(string modelPath)
    {
        if (!File.Exists(modelPath))
            throw new FileNotFoundException("Model dosyası bulunamadı: " + modelPath);

        var ml = new MLContext();
        ITransformer model = ml.Model.Load(modelPath, out _);
        _engine = ml.Model.CreatePredictionEngine<ModelInput, ModelOutput>(model);

        // Score dizisindeki sıranın hangi etikete ait olduğu modelden okunur.
        VBuffer<ReadOnlyMemory<char>> keys = default;
        _engine.OutputSchema["LabelKey"].GetKeyValues(ref keys);
        _labels = keys.DenseValues().Select(k => k.ToString()).ToArray();
    }

    /// <summary>Tüm sınıfların olasılıklarını büyükten küçüğe döndürür.</summary>
    public List<ClassScore> Predict(byte[] image)
    {
        ModelOutput output = _engine.Predict(new ModelInput { Image = image });

        return _labels
            .Select((label, i) => new ClassScore(label, output.Score[i]))
            .OrderByDescending(s => s.Probability)
            .ToList();
    }

    public void Dispose() => _engine.Dispose();
}
