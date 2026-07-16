using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RagPipeline.Core;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
    var chromaUrl = Environment.GetEnvironmentVariable("RAG_CHROMA_URL") ?? "http://localhost:8000";
        // Register a single HttpClient instance as a singleton to avoid needing Microsoft.Extensions.Http here.
        services.AddSingleton(new System.Net.Http.HttpClient { BaseAddress = new Uri(chromaUrl) });
        services.AddSingleton(sp => new ChromaClient(sp.GetRequiredService<System.Net.Http.HttpClient>()));
    })
    .ConfigureLogging(logging => logging.AddConsole())
    .Build();

using var scope = host.Services.CreateScope();
var services = scope.ServiceProvider;
var logger = services.GetRequiredService<ILogger<Program>>();
var chroma = services.GetRequiredService<ChromaClient>();

logger.LogInformation("Initializing AI Brain...");

var collection = await chroma.GetOrCreateCollectionAsync(
    "docs",
    new Dictionary<string, object> { ["hnsw:space"] = "cosine" });

var count = await collection.CountAsync();

logger.LogInformation("Brain Created: {Name}", collection.Name);
logger.LogInformation("Memories: {Count}", count);
logger.LogInformation("AI Brain Ready!");
