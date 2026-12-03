namespace ImageClassifierApp.Ml;

/// <summary>Bir dosyanın tahmin sonucu. Okunamayan dosyada Error doludur.</summary>
public record PredictionRecord(string FilePath, string Label, float Probability, string Error = "")
{
    public bool Succeeded => Error.Length == 0;

    /// <summary>Tek dosyayı tahmin eder; hatayı fırlatmak yerine sonuca yazar.</summary>
    public static PredictionRecord Create(ImageClassifier classifier, string path)
    {
        try
        {
            ClassScore best = classifier.Predict(ImageFile.Read(path))[0];
            return new PredictionRecord(path, best.Label, best.Probability);
        }
        catch (Exception ex)
        {
            // toplu tahminde bozuk bir dosya diğerlerini durdurmasın
            return new PredictionRecord(path, "", 0, ex.Message);
        }
    }
}
