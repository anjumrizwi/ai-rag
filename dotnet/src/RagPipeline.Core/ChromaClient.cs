using System.Net.Http.Json;
using System.Text.Json;

namespace RagPipeline.Core;

/// <summary>
/// Thin HTTP wrapper over a Chroma server's REST API (v2), targeting the routes exposed by
/// chromadb's FastAPI server (tenant/database-scoped collections). Mirrors the subset of
/// chromadb.PersistentClient operations the demo scripts use: get_or_create_collection, add,
/// query, count. Run the server with `chroma run --path ./chroma_db` (see README-dotnet.md).
/// </summary>
public sealed class ChromaClient
{
    private readonly HttpClient _http;
    private readonly string _tenant;
    private readonly string _database;

    public ChromaClient(HttpClient httpClient, string tenant = "default_tenant", string database = "default_database")
    {
        _http = httpClient;
        _tenant = tenant;
        _database = database;
    }

    public async Task<ChromaCollection> GetOrCreateCollectionAsync(
        string name,
        Dictionary<string, object>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        var body = new
        {
            name,
            metadata,
            get_or_create = true,
        };

        var url = $"/api/v2/tenants/{_tenant}/databases/{_database}/collections";
        var response = await _http.PostAsJsonAsync(url, body, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        var id = json.GetProperty("id").GetString()!;
        return new ChromaCollection(this, id, name);
    }

    /// <summary>Gets an existing collection by name (fails if it doesn't exist) - mirrors client.get_collection.</summary>
    public async Task<ChromaCollection> GetCollectionAsync(string name, CancellationToken cancellationToken = default)
    {
        var url = $"/api/v2/tenants/{_tenant}/databases/{_database}/collections/{Uri.EscapeDataString(name)}";
        var response = await _http.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        var id = json.GetProperty("id").GetString()!;
        return new ChromaCollection(this, id, name);
    }

    internal async Task AddAsync(
        string collectionId,
        IReadOnlyList<string> ids,
        IReadOnlyList<float[]> embeddings,
        IReadOnlyList<string>? documents,
        IReadOnlyList<Dictionary<string, object>?>? metadatas,
        CancellationToken cancellationToken)
    {
        var body = new
        {
            ids,
            embeddings,
            documents,
            metadatas,
        };

        var url = $"/api/v2/tenants/{_tenant}/databases/{_database}/collections/{collectionId}/add";
        var response = await _http.PostAsJsonAsync(url, body, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    internal async Task<ChromaQueryResult> QueryAsync(
        string collectionId,
        IReadOnlyList<float[]> queryEmbeddings,
        int nResults,
        CancellationToken cancellationToken)
    {
        var body = new
        {
            query_embeddings = queryEmbeddings,
            n_results = nResults,
            include = new[] { "documents", "metadatas", "distances" },
        };

        var url = $"/api/v2/tenants/{_tenant}/databases/{_database}/collections/{collectionId}/query";
        var response = await _http.PostAsJsonAsync(url, body, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<ChromaQueryResult>(cancellationToken: cancellationToken);
        return result ?? new ChromaQueryResult();
    }

    internal async Task<long> CountAsync(string collectionId, CancellationToken cancellationToken)
    {
        var url = $"/api/v2/tenants/{_tenant}/databases/{_database}/collections/{collectionId}/count";
        var response = await _http.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        return long.Parse(text);
    }
}

public sealed class ChromaCollection
{
    private readonly ChromaClient _client;

    public string Id { get; }
    public string Name { get; }

    internal ChromaCollection(ChromaClient client, string id, string name)
    {
        _client = client;
        Id = id;
        Name = name;
    }

    public Task AddAsync(
        IReadOnlyList<string> ids,
        IReadOnlyList<float[]> embeddings,
        IReadOnlyList<string>? documents = null,
        IReadOnlyList<Dictionary<string, object>?>? metadatas = null,
        CancellationToken cancellationToken = default)
        => _client.AddAsync(Id, ids, embeddings, documents, metadatas, cancellationToken);

    /// <summary>Queries with a single embedding vector and returns just that query's hits.</summary>
    public async Task<List<ChromaHit>> QueryAsync(float[] queryEmbedding, int nResults = 3, CancellationToken cancellationToken = default)
    {
        var result = await _client.QueryAsync(Id, [queryEmbedding], nResults, cancellationToken);
        if (result.Ids.Count == 0)
        {
            return [];
        }

        var ids = result.Ids[0];
        var hits = new List<ChromaHit>(ids.Count);

        for (var i = 0; i < ids.Count; i++)
        {
            var document = result.Documents is { Count: > 0 } docs && i < docs[0].Count ? docs[0][i] : null;
            var metadata = result.Metadatas is { Count: > 0 } metas && i < metas[0].Count ? metas[0][i] : null;
            var distance = result.Distances is { Count: > 0 } dists && i < dists[0].Count ? dists[0][i] : (double?)null;
            hits.Add(new ChromaHit(ids[i], document, metadata, distance));
        }

        return hits;
    }

    public Task<long> CountAsync(CancellationToken cancellationToken = default) => _client.CountAsync(Id, cancellationToken);
}
