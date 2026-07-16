namespace RagPipeline.Core;

public sealed class EmbeddingOptions
{
    /// <summary>
    /// Path to directory containing model.onnx and vocab.txt. Can be absolute or relative to app base directory.
    /// If null/empty the application will try RAG_MODEL_DIR environment variable and then a default under AppContext.BaseDirectory.
    /// </summary>
    public string? ModelDirectory { get; set; }
}
