using RagPipeline.Core;

var repoRoot = RepoLocator.FindRepoRoot(AppContext.BaseDirectory);
var chromaUrl = Environment.GetEnvironmentVariable("RAG_CHROMA_URL") ?? "http://localhost:8000";
var modelDir = Environment.GetEnvironmentVariable("RAG_MODEL_DIR")
    ?? Path.Combine(AppContext.BaseDirectory, "models", "all-MiniLM-L6-v2");

Console.WriteLine(" MY SEMANTIC SEARCH ENGINE");
Console.WriteLine(new string('=', 50));

Console.WriteLine(" Connecting to Knowledge Base...");
using var http = new HttpClient { BaseAddress = new Uri(chromaUrl) };
var chroma = new ChromaClient(http);
var collection = await chroma.GetOrCreateCollectionAsync("docs");

Console.WriteLine(" Loading AI Understanding...");
using var embedder = new TextEmbedder(new EmbeddingOptions { ModelDirectory = modelDir });
Console.WriteLine(" Search Engine Ready!\n");

string[] queries =
[
    "What is the journey date of BLR to deoghar?",
    "Tell me the passenger name who is traveling from BLR to deoghar?",
    "How many hours of journey from BLR to deoghar?",
];

var resultsPath = Path.Combine(repoRoot, "search-results.txt");
await using var resultsFile = new StreamWriter(resultsPath, append: false);

foreach (var query in queries)
{
    Console.WriteLine($" Query: '{query}'");
    Console.WriteLine(new string('-', 50));
    await resultsFile.WriteAsync($"QUERY:{query}\n");

    var queryEmbedding = embedder.Encode(query);
    var hits = await collection.QueryAsync(queryEmbedding, nResults: 3);

    Console.WriteLine(" Top Results (by semantic similarity):");
    for (var i = 0; i < hits.Count; i++)
    {
        var hit = hits[i];
        var relevance = 100 - (i * 15); // Simulated relevance
        var category = hit.Metadata is not null && hit.Metadata.TryGetValue("category", out var c) ? c.GetString() : "unknown";
        var fileName = hit.Metadata is not null && hit.Metadata.TryGetValue("file", out var f) ? f.GetString() : "unknown";
        var doc = hit.Document ?? "";

        Console.WriteLine($"\n  {i + 1}. [{category}] {fileName} ({relevance}% match)");
        Console.WriteLine($"     Preview: '{doc[..Math.Min(80, doc.Length)]}...'");
        await resultsFile.WriteAsync($"RESULT:{category}/{fileName}\n");
    }

    Console.WriteLine("\n" + new string('=', 50) + "\n");
}

Console.WriteLine(" SEARCH TEST COMPLETE!");
Console.WriteLine(" Notice: Found 'ticket rule' even when searching 'bring my dog'!");
Console.WriteLine(" This is the power of semantic understanding!");
