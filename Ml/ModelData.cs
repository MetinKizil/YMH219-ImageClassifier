namespace ImageClassifierApp.Ml;

/// <summary>Modelin girdisi: görüntünün byte'ları ve (eğitimde) etiketi.</summary>
public class ModelInput
{
    public byte[] Image { get; set; } = Array.Empty<byte>();
    public string Label { get; set; } = "";
}

/// <summary>Modelin çıktısı. Score dizisi her sınıfın olasılığını tutar.</summary>
public class ModelOutput
{
    public string PredictedLabel { get; set; } = "";
    public float[] Score { get; set; } = Array.Empty<float>();
}
