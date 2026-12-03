using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Vision;

namespace ImageClassifierApp.Ml;

/// <summary>Eğitimin özeti.</summary>
public record TrainingResult(int ImageCount, int CategoryCount, double Accuracy);

/// <summary>
/// Hazır MobileNetV2 ağını kullanarak (aktarımlı öğrenme) görüntü sınıflandırma modeli eğitir.
/// </summary>
public class ModelTrainer
{
    public TrainingResult Train(string datasetFolder, string modelPath, IProgress<string>? progress = null)
    {
        progress?.Report("Resimler okunuyor...");
        List<ModelInput> images = Dataset.Load(datasetFolder);

        var ml = new MLContext(seed: 1); // sabit tohum: sonuçlar tekrarlanabilir
        IDataView data = ml.Data.ShuffleRows(ml.Data.LoadFromEnumerable(images), seed: 1);
        var split = ml.Data.TrainTestSplit(data, testFraction: 0.2, seed: 1); // %20 sınama için ayrılır

        var options = new ImageClassificationTrainer.Options
        {
            FeatureColumnName = nameof(ModelInput.Image),
            LabelColumnName = "LabelKey",
            Arch = ImageClassificationTrainer.Architecture.MobilenetV2,
            Epoch = 100,
            BatchSize = 10,
            LearningRate = 0.01f,
            // ara dosyalar geçici klasörde tutulur
            WorkspacePath = Path.Combine(Path.GetTempPath(), "YMH219-ImageClassifier"),
            MetricsCallback = metrics => progress?.Report("Eğitiliyor: " + metrics)
        };

        // etiket metni -> sayı, eğitim, tahmin edilen sayı -> etiket metni
        var pipeline = ml.Transforms.Conversion.MapValueToKey("LabelKey", nameof(ModelInput.Label),
                keyOrdinality: Microsoft.ML.Transforms.ValueToKeyMappingEstimator.KeyOrdinality.ByValue)
            .Append(ml.MulticlassClassification.Trainers.ImageClassification(options))
            .Append(ml.Transforms.Conversion.MapKeyToValue(nameof(ModelOutput.PredictedLabel)));

        progress?.Report("Eğitim başlıyor (ilk seferde temel ağ indirilir)...");
        ITransformer model = pipeline.Fit(split.TrainSet);

        progress?.Report("Sınanıyor...");
        MulticlassClassificationMetrics result =
            ml.MulticlassClassification.Evaluate(model.Transform(split.TestSet), labelColumnName: "LabelKey");

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(modelPath))!);
        ml.Model.Save(model, split.TrainSet.Schema, modelPath);

        return new TrainingResult(images.Count, images.Select(i => i.Label).Distinct().Count(), result.MicroAccuracy);
    }
}
