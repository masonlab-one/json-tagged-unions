using System.Text.Json;
using System.Text.Json.Nodes;

namespace MasonLab.Json.TaggedUnions.OpenApi.Tests;

/// <summary>A generated OpenAPI document and the JSON options of the API that produced it.</summary>
internal sealed record GeneratedDocument(string Text, JsonObject Root, JsonSerializerOptions SerializerOptions)
{
    public JsonObject Schemas => Root["components"]!["schemas"]!.AsObject();

    public JsonObject Schema(string id) =>
        Schemas[id]?.AsObject() ?? throw new KeyNotFoundException($"No component '{id}'. Components: {string.Join(", ", Schemas.Select(p => p.Key))}");
}
