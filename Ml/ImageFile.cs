using System.Drawing.Imaging;

namespace ImageClassifierApp.Ml;

/// <summary>Tahmine verilecek resim dosyasını okur ve doğrular.</summary>
public static class ImageFile
{
    /// <summary>Dosya gerçek bir JPG/PNG değilse InvalidDataException fırlatır.</summary>
    public static byte[] Read(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);

        try
        {
            using var stream = new MemoryStream(bytes);
            using Image image = Image.FromStream(stream);
            if (image.RawFormat.Equals(ImageFormat.Jpeg) || image.RawFormat.Equals(ImageFormat.Png))
                return bytes;
        }
        catch (ArgumentException)
        {
            // resim olarak açılamadı; aşağıda bildirilir
        }

        throw new InvalidDataException("Dosya geçerli bir JPG veya PNG resmi değil.");
    }
}
