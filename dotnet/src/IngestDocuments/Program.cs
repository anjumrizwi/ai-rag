using RagPipeline.Core;

var repoRoot = RepoLocator.FindRepoRoot(AppContext.BaseDirectory);
var chromaUrl = Environment.GetEnvironmentVariable("RAG_CHROMA_URL") ?? "http://localhost:8000";
var modelDir = Environment.GetEnvironmentVariable("RAG_MODEL_DIR")
    ?? Path.Combine(AppContext.BaseDirectory, "models", "all-MiniLM-L6-v2");
var docsRoot = new DirectoryInfo(Path.Combine(repoRoot, "docs"));

Console.WriteLine("MY TECHCORP KNOWLEDGE INGESTION SYSTEM");
Console.WriteLine(new string('=', 50));

Console.WriteLine("Connecting to AI Brain (from Task 3)...");
using var http = new HttpClient { BaseAddress = new Uri(chromaUrl) };
var chroma = new ChromaClient(http);
var collection = await chroma.GetOrCreateCollectionAsync("docs");

Console.WriteLine("Loading Semantic Processor (from Task 5)...");
using var embedder = new TextEmbedder(new EmbeddingOptions { ModelDirectory = modelDir });
// touched to force rebuild
Console.WriteLine("All systems online!\n");

Console.WriteLine("Beginning knowledge transfer...");
var docCount = 0;
var totalChunks = 0;

(string? Text, string? SkipReason) ReadDocumentText(FileInfo docFile)
{
    if (string.Equals(docFile.Extension, ".pdf", StringComparison.OrdinalIgnoreCase))
    {
        try
        {
            return (PdfTextExtractor.ExtractText(docFile.FullName), null);
        }
        catch (Exception ex)
        {
            return (null, $"skipped: PDF read failed ({ex.Message})");
        }
    }

    return (File.ReadAllText(docFile.FullName), null);
}

List<FileInfo> DocsIn(DirectoryInfo dir) =>
    dir.EnumerateFiles("*.txt").Concat(dir.EnumerateFiles("*.pdf")).ToList();

var sources = new List<(string Name, List<FileInfo> Files)>();

if (docsRoot.Exists)
{
    var rootDocs = DocsIn(docsRoot);
    if (rootDocs.Count > 0)
    {
        sources.Add(("docs", rootDocs));
    }

    foreach (var category in docsRoot.EnumerateDirectories())
    {
        var categoryDocs = DocsIn(category);
        if (categoryDocs.Count > 0)
        {
            sources.Add((category.Name, categoryDocs));
        }
    }
}

foreach (var (sourceName, sourceDocs) in sources)
{
    Console.WriteLine($"\nProcessing {sourceName}:");

    foreach (var doc in sourceDocs)
    {
        Console.Write($"  {doc.Name}");

        var (content, skipReason) = ReadDocumentText(doc);
        if (skipReason is not null)
        {
            Console.WriteLine($" ({skipReason})");
            continue;
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            Console.WriteLine(" (skipped: no extractable text)");
            continue;
        }

        // Same sliding-window chunking as the Python ingest script: 500-char windows, stride 400.
        var chunks = new List<string>();
        for (var i = 0; i < content.Length; i += 400)
        {
            chunks.Add(content[i..Math.Min(i + 500, content.Length)]);
        }

        var docStem = Path.GetFileNameWithoutExtension(doc.Name);
        var ids = new List<string>(chunks.Count);
        var embeddings = new List<float[]>(chunks.Count);
        var metadatas = new List<Dictionary<string, object>?>(chunks.Count);

        for (var i = 0; i < chunks.Count; i++)
        {
            ids.Add($"{docStem}_{i}");
            embeddings.Add(embedder.Encode(chunks[i]));
            metadatas.Add(new Dictionary<string, object> { ["file"] = doc.Name, ["category"] = sourceName });
        }

        await collection.AddAsync(ids, embeddings, chunks, metadatas);
        totalChunks += chunks.Count;

        docCount++;
        Console.WriteLine($" ({chunks.Count} chunks)");
    }
}

Console.WriteLine("\n" + new string('=', 50));
Console.WriteLine("INGESTION COMPLETE!");
Console.WriteLine("Statistics:");
Console.WriteLine($"   - Documents processed: {docCount}");
Console.WriteLine($"   - Knowledge chunks: {totalChunks}");
Console.WriteLine($"   - AI IQ increased: +{docCount * 10} points");
Console.WriteLine("\nValue delivered: $500K in searchable knowledge!");

var finalCount = await collection.CountAsync();
File.WriteAllText(Path.Combine(repoRoot, "ingest-complete.txt"), $"DOCS:{docCount},CHUNKS:{finalCount}");
