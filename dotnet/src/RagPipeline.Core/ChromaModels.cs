using System.Text.Json;
using System.Text.Json.Serialization;

namespace RagPipeline.Core;

public sealed class ChromaQueryResult
{
    [JsonPropertyName("ids")]
    public List<List<string>> Ids { get; set; } = [];

    [JsonPropertyName("documents")]
    public List<List<string?>>? Documents { get; set; }

    [JsonPropertyName("metadatas")]
    public List<List<Dictionary<string, JsonElement>?>>? Metadatas { get; set; }

    [JsonPropertyName("distances")]
    public List<List<double>>? Distances { get; set; }
}

public sealed record ChromaHit(string Id, string? Document, Dictionary<string, JsonElement>? Metadata, double? Distance);
