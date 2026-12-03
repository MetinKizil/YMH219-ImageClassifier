namespace ImageClassifierApp.Ml;

/// <summary>"klasör/kategori/resim.jpg" düzenindeki etiketli veri setini okur.</summary>
public static class Dataset
{
    private const int MinImagesPerCategory = 10;

    public static bool IsSupported(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        return extension is ".jpg" or ".jpeg" or ".png";
    }

    /// <summary>Alt klasör adı etiket olur. Veri yetersizse açıklayıcı hata fırlatır.</summary>
    public static List<ModelInput> Load(string folder)
    {
        if (!Directory.Exists(folder))
            throw new DirectoryNotFoundException("Veri seti klasörü bulunamadı: " + folder);

        var images = new List<ModelInput>();
        int categories = 0;

        foreach (string categoryFolder in Directory.GetDirectories(folder))
        {
            string label = Path.GetFileName(categoryFolder);
            string[] files = Directory.GetFiles(categoryFolder).Where(IsSupported).ToArray();
            if (files.Length == 0) continue;

            if (files.Length < MinImagesPerCategory)
                throw new InvalidDataException($"\"{label}\" kategorisinde en az {MinImagesPerCategory} resim olmalı.");

            categories++;
            images.AddRange(files.Select(f => new ModelInput { Image = File.ReadAllBytes(f), Label = label }));
        }

        if (categories < 2)
            throw new InvalidDataException("En az iki kategori klasörü gerekli.");

        return images;
    }
}
