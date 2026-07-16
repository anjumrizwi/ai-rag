using RagPipeline.Core;

var modelDir = Environment.GetEnvironmentVariable("RAG_MODEL_DIR")
    ?? Path.Combine(AppContext.BaseDirectory, "models", "all-MiniLM-L6-v2");

Console.WriteLine(" Loading local AI Brain (all-MiniLM-L6-v2 via ONNX Runtime)...");
using var embedder = new TextEmbedder(new EmbeddingOptions { ModelDirectory = modelDir });
Console.WriteLine($" Brain loaded! {TextEmbedder.Dimensions}-dim vectors ready!\n");

string[] sentences =
[
    "Dogs are not allowed in the office on Fridays",
    "Pets can not come to work on Furry Fridays",
    "Remote work policy allows 3 days from home",
];

Console.WriteLine(" Converting text to vectors...");
var embeddings = embedder.EncodeBatch(sentences);
Console.WriteLine($" Created {embeddings.Count} vectors of {embeddings[0].Length} dimensions each!\n");

static float Dot(float[] a, float[] b)
{
    float sum = 0;
    for (var i = 0; i < a.Length; i++)
    {
        sum += a[i] * b[i];
    }

    return sum;
}

var sim12 = Dot(embeddings[0], embeddings[1]);
var sim13 = Dot(embeddings[0], embeddings[2]);

Console.WriteLine(" Semantic Similarity Analysis:");
Console.WriteLine(new string('=', 50));
Console.WriteLine("'Dogs allowed' <-> 'Pets permitted'");
Console.WriteLine($"Similarity: {sim12:F3} (Very Related! )\n");

Console.WriteLine("'Dogs allowed' <-> 'Remote work'");
Console.WriteLine($"Similarity: {sim13:F3} (Not Related )\n");

// The original Python multiplies an empty string by the score (`'' * int(...)`), which is always
// empty - kept as-is here for parity rather than "fixing" it into a real bar chart.
Console.WriteLine(" Similarity Scale:");
Console.WriteLine("0.0  1.0");
Console.WriteLine("     Remote " + string.Empty);
Console.WriteLine("     Pets   " + string.Empty);

var outputPath = Path.Combine(AppContext.BaseDirectory, "embedding-test.txt");
File.WriteAllText(outputPath, $"SIM_PET:{sim12:F3},SIM_REMOTE:{sim13:F3}");

Console.WriteLine("\n You've unlocked semantic understanding!");
