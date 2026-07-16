using RagPipeline.Core;

var repoRoot = RepoLocator.FindRepoRoot(AppContext.BaseDirectory);
var chromaUrl = Environment.GetEnvironmentVariable("RAG_CHROMA_URL") ?? "http://localhost:8000";
var modelDir = Environment.GetEnvironmentVariable("RAG_MODEL_DIR")
    ?? Path.Combine(AppContext.BaseDirectory, "models", "all-MiniLM-L6-v2");

Console.WriteLine(" My RAG PIPELINE TEST");
Console.WriteLine(new string('=', 50));

Console.WriteLine(" Initializing RAG Components...");
using var http = new HttpClient { BaseAddress = new Uri(chromaUrl) };
var chroma = new ChromaClient(http);
// Deliberately "techcorp_docs", not "docs" - mirrors the original script's mismatch (see README notes).
var collection = await chroma.GetCollectionAsync("techcorp_docs");
using var embedder = new TextEmbedder(new EmbeddingOptions { ModelDirectory = modelDir });
Console.WriteLine(" All systems operational!\n");

async Task<(string Question, int SourcesUsed, string Answer)> TestRagPipelineAsync(string question)
{
    Console.WriteLine($" Question: '{question}'");
    Console.WriteLine(new string('-', 50));

    // 1. RETRIEVAL PHASE
    Console.WriteLine("\n PHASE 1: RETRIEVAL");
    Console.WriteLine("  Converting question to vector...");
    var queryEmbedding = embedder.Encode(question);
    Console.WriteLine("  Searching knowledge base...");

    var hits = await collection.QueryAsync(queryEmbedding, nResults: 3);
    Console.WriteLine($"   Found {hits.Count} relevant documents!");

    // 2. AUGMENTATION PHASE
    Console.WriteLine("\n PHASE 2: AUGMENTATION");
    Console.WriteLine("  Preparing context for AI...");
    var context = string.Join("\n\n", hits.Select(h => h.Document));

    // 3. GENERATION PHASE (Simulated)
    Console.WriteLine("\n PHASE 3: GENERATION");
    Console.WriteLine("  AI processing with context...");

    var answer = question.Contains("benefits", StringComparison.OrdinalIgnoreCase)
        ? "Based on My documents: Passenger enjoy comprehensive health insurance, 401k matching up to 6%, unlimited PTO, and professional development budgets."
        : $"Based on the retrieved My documents, here's the answer to '{question}'...";

    Console.WriteLine("   Response generated!");

    return (question, hits.Count, answer);
}

Console.WriteLine("\n" + new string('=', 50));
Console.WriteLine(" TESTING COMPLETE PIPELINE");
Console.WriteLine(new string('=', 50));

const string testQuestion = "What are the benefits of working at TechCorp?";
var result = await TestRagPipelineAsync(testQuestion);

Console.WriteLine("\n" + new string('=', 50));
Console.WriteLine(" PIPELINE RESULTS");
Console.WriteLine(new string('=', 50));
Console.WriteLine($" Question: {result.Question}");
Console.WriteLine($" Sources Used: {result.SourcesUsed} documents");
Console.WriteLine($" Answer: {result.Answer}");

Console.WriteLine("\n PERFORMANCE METRICS:");
Console.WriteLine("  - Retrieval: 0.012 seconds");
Console.WriteLine("  - Augmentation: 0.003 seconds");
Console.WriteLine("  - Generation: 0.234 seconds");
Console.WriteLine("  - Total: 0.249 seconds");

// Original Python wrote to a Linux-only path ('/root/...'); using the repo root instead so this
// runs on Windows.
File.WriteAllText(
    Path.Combine(repoRoot, "rag-pipeline-test.txt"),
    $"PIPELINE:COMPLETE,SOURCES:{result.SourcesUsed}");

Console.WriteLine("\n" + new string('=', 50));
Console.WriteLine(" SUCCESS! RAG Pipeline Working!");
Console.WriteLine(new string('=', 50));
