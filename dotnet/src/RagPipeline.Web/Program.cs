using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RagPipeline.Core;

var builder = WebApplication.CreateBuilder(args);

// Configuration and services
var chromaUrl = builder.Configuration["RAG_CHROMA_URL"] ?? Environment.GetEnvironmentVariable("RAG_CHROMA_URL") ?? "http://localhost:8000";
builder.Services.AddHttpClient("chroma", c => c.BaseAddress = new Uri(chromaUrl));

// Bind embedding options (ModelDirectory can come from appsettings or environment variable RAG_MODEL_DIR)
builder.Services.Configure<EmbeddingOptions>(builder.Configuration.GetSection("Embedding") );
// allow environment variable fallback for simple usage
var envModelDir = Environment.GetEnvironmentVariable("RAG_MODEL_DIR");
if (!string.IsNullOrWhiteSpace(envModelDir))
{
    builder.Services.Configure<EmbeddingOptions>(o => o.ModelDirectory = envModelDir);
}

builder.Services.AddSingleton<ITextEmbedder>(sp =>
{
    var opts = sp.GetRequiredService<IOptions<EmbeddingOptions>>().Value;
    return new TextEmbedder(opts);
});

builder.Services.AddSingleton<ChromaClient>(sp => new ChromaClient(sp.GetRequiredService<System.Net.Http.IHttpClientFactory>().CreateClient("chroma")));

var app = builder.Build();

// Resolve services
var chroma = app.Services.GetRequiredService<ChromaClient>();
var embedder = app.Services.GetRequiredService<ITextEmbedder>();

ChromaCollection? collectionCache = null;

async Task<ChromaCollection> GetCollectionAsync()
{
    return collectionCache ??= await chroma.GetOrCreateCollectionAsync("docs");
}

async Task<List<SearchHit>> RetrieveHitsAsync(string query, int nResults)
{
    var collection = await GetCollectionAsync();
    var embedding = embedder.Encode(query);
    var hits = await collection.QueryAsync(embedding, nResults);

    var results = new List<SearchHit>(hits.Count);
    for (var i = 0; i < hits.Count; i++)
    {
        var hit = hits[i];
        var category = hit.Metadata is not null && hit.Metadata.TryGetValue("category", out var c) ? c.GetString() : "unknown";
        var file = hit.Metadata is not null && hit.Metadata.TryGetValue("file", out var f) ? f.GetString() : "unknown";
        double? score = hit.Distance is null ? null : Math.Max(0.0, Math.Min(1.0, 1.0 - hit.Distance.Value));
        var doc = hit.Document ?? "";

        results.Add(new SearchHit(
            Rank: i + 1,
            File: file ?? "unknown",
            Category: category ?? "unknown",
            Score: score,
            Preview: doc[..Math.Min(280, doc.Length)],
            Document: doc));
    }

    return results;
}

string BuildAnswer(string query, IReadOnlyList<SearchHit> hits)
{
    if (hits.Count == 0)
    {
        return "I could not find relevant context in the current vector store.";
    }

    var top = hits[0];
    var lines = new List<string>
    {
        $"Based on the indexed documents, the best match for '{query}' is from {top.File}.",
        $"Top evidence: {top.Preview}",
    };

    var extraSources = hits.Skip(1).Take(2).Select(h => $"{h.Category}/{h.File}").ToList();
    if (extraSources.Count > 0)
    {
        lines.Add("Related sources: " + string.Join(", ", extraSources));
    }

    return string.Join("\n", lines);
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapPost("/search", async (QueryRequest? body) =>
{
    var query = body?.Query?.Trim() ?? "";
    if (query.Length == 0)
    {
        return Results.BadRequest(new { error = "Query is required." });
    }

    var nResults = Math.Clamp(body?.NResults ?? 3, 1, 10);
    var hits = await RetrieveHitsAsync(query, nResults);

    var results = hits.Select(h => new SearchResultDto(h.Rank, h.File, h.Category, h.Score, h.Preview)).ToList();
    return Results.Ok(new { query, count = results.Count, results });
});

app.MapPost("/ask", async (QueryRequest? body) =>
{
    var query = body?.Query?.Trim() ?? "";
    if (query.Length == 0)
    {
        return Results.BadRequest(new { error = "Question is required." });
    }

    var nResults = Math.Clamp(body?.NResults ?? 5, 1, 10);
    var hits = await RetrieveHitsAsync(query, nResults);
    var answer = BuildAnswer(query, hits);

    var sources = hits.Select(h => new SearchResultDto(h.Rank, h.File, h.Category, h.Score, h.Preview)).ToList();
    return Results.Ok(new { query, answer, count = sources.Count, sources });
});

app.Run();

internal sealed record SearchHit(int Rank, string File, string Category, double? Score, string Preview, string Document);

internal sealed record SearchResultDto(int Rank, string File, string Category, double? Score, string Preview);

internal sealed record QueryRequest(
    [property: JsonPropertyName("query")] string? Query,
    [property: JsonPropertyName("n_results")] int? NResults);
