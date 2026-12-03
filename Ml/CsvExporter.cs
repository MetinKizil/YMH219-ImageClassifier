using System.Globalization;
using System.Text;

namespace ImageClassifierApp.Ml;

/// <summary>Tahmin sonuçlarını CSV dosyasına yazar.</summary>
public static class CsvExporter
{
    // Türkçe Excel'in doğrudan açabilmesi için ayraç ';' ve ondalık işareti ',' kullanılır.
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static void Save(IEnumerable<PredictionRecord> records, string path)
    {
        using var writer = new StreamWriter(path, append: false, new UTF8Encoding(true));
        writer.WriteLine("Dosya;Tahmin;Güven (%);Hata");

        foreach (PredictionRecord r in records)
        {
            string confidence = r.Succeeded ? (r.Probability * 100).ToString("F1", Turkish) : "";
            writer.WriteLine(string.Join(";", Quote(r.FilePath), Quote(r.Label), confidence, Quote(r.Error)));
        }
    }

    // İçinde ';' veya tırnak olan metin sütunları bozmasın.
    private static string Quote(string text) => "\"" + text.Replace("\"", "\"\"") + "\"";
}
