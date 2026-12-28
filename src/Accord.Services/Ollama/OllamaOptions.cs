namespace Accord.Services.Ollama;

public sealed class OllamaOptions
{
    public const string SECTION_NAME = "Ollama";
    private const string DEFAULT_MODEL = "qwen3:0.6b";

    public string? BaseUrl { get; set; }
    public string Model
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? DEFAULT_MODEL : value;
    } = DEFAULT_MODEL;
}
