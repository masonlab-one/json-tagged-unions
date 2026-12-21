using System.Text.Json;
using Json.Schema;

namespace MasonLab.Json.TaggedUnions.OpenApi.Tests;

// JSON written by the generated converters must validate against the generated schema, and JSON the converters reject
// must not. The components are evaluated as JSON Schema 2020-12, the dialect of OpenAPI 3.1.
public sealed class SchemaValidationTests
{
    [Fact]
    public async Task Every_case_written_by_the_converter_validates()
    {
        var document = await OpenApiDocuments.GenerateAsync();
        var options = document.SerializerOptions;

        AssertValid(document, "Pet", JsonSerializer.Serialize<Pet>(new Cat("Tom", 9), options));
        AssertValid(document, "Pet", JsonSerializer.Serialize<Pet>(new Dog("Rex", true), options));
        AssertValid(document, "Animal", JsonSerializer.Serialize<Animal>(new Cat("Tom", 9), options));
        AssertValid(document, "Service", JsonSerializer.Serialize<Service>(new GuideDog("Rex", "Trainer"), options));
        AssertValid(document, "Reading", JsonSerializer.Serialize<Reading>(42, options));
        AssertValid(document, "Reading", JsonSerializer.Serialize<Reading>("n/a", options));
        AssertValid(document, "Reading", JsonSerializer.Serialize<Reading>(new Sensor("t1", 21.5), options));
        AssertValid(document, "Reading", JsonSerializer.Serialize<Reading>(new[] { 1, 2 }, options));
        AssertValid(document, "Nest", JsonSerializer.Serialize<Nest>((Inner)new Cat("Tom", 9), options));
        AssertValid(document, "Nest", JsonSerializer.Serialize<Nest>(new Sensor("t1", 21.5), options));
        AssertValid(document, "Outer", JsonSerializer.Serialize<Outer>((Inner)new Dog("Rex", false), options));
        AssertValid(document, "Outer", JsonSerializer.Serialize<Outer>((Scalar)7L, options));
        AssertValid(document, "Outer", JsonSerializer.Serialize<Outer>((Scalar)"seven", options));
        AssertValid(document, "ResultOfOrder", JsonSerializer.Serialize<Result<Order>>(new Order(1, 9.5m), options));
        AssertValid(document, "ResultOfOrder", JsonSerializer.Serialize<Result<Order>>(new Failure("E1", "Out of stock"), options));
        AssertValid(document, "ResultOfint", JsonSerializer.Serialize<Result<int>>(3, options));
        AssertValid(document, "ResultOfint", JsonSerializer.Serialize<Result<int>>(new Failure("E1", "Bad"), options));
        AssertValid(document, "Tree", JsonSerializer.Serialize<Tree>(new Node(new Leaf(1), new Node(new Leaf(2), new Leaf(3))), options));
        AssertValid(document, "Owner", JsonSerializer.Serialize(new Owner("North Shelter", new Dog("Rex", true)), options));
        AssertValid(document, "Loose", JsonSerializer.Serialize<Loose>(JsonElement.Parse("[1]"), options));
    }

    [Fact]
    public async Task Written_JSON_puts_the_tag_where_the_schema_says()
    {
        var document = await OpenApiDocuments.GenerateAsync();

        var json = JsonSerializer.Serialize<Pet>(new Cat("Tom", 9), document.SerializerOptions);

        Assert.Equal("""{"kind":"cat","name":"Tom","lives":9}""", json);
    }

    [Theory]
    [InlineData("Pet", """{"name":"Tom","lives":9}""")]
    [InlineData("Pet", """{"kind":"cow","name":"Tom","lives":9}""")]
    [InlineData("Pet", """{"kind":"dog","name":"Tom","lives":9}""")]
    [InlineData("Pet", """{"kind":7,"name":"Tom","lives":9}""")]
    [InlineData("Animal", """{"kind":"cat","name":"Tom","lives":9}""")]
    [InlineData("Reading", "true")]
    [InlineData("Reading", """{"id":"t1","celsius":21.5}""")]
    [InlineData("ResultOfOrder", """{"$type":"failure","number":1,"total":9.5}""")]
    public async Task JSON_without_the_right_tag_does_not_validate(string schemaId, string json)
    {
        var document = await OpenApiDocuments.GenerateAsync();

        Assert.False(Evaluate(document, schemaId, json).IsValid, $"{json} should not validate against {schemaId}.");
    }

    private static void AssertValid(GeneratedDocument document, string schemaId, string json)
    {
        var results = Evaluate(document, schemaId, json);
        Assert.True(results.IsValid, $"{json} should validate against {schemaId}.");
    }

    private static EvaluationResults Evaluate(GeneratedDocument document, string schemaId, string json)
    {
        var defs = document.Schemas.ToJsonString().Replace("#/components/schemas/", "#/$defs/", StringComparison.Ordinal);
        var text = $$"""{"$schema":"https://json-schema.org/draft/2020-12/schema","$defs":{{defs}},"$ref":"#/$defs/{{schemaId}}"}""";
        var schema = JsonSchema.FromText(text, new BuildOptions { SchemaRegistry = new SchemaRegistry() }, new Uri($"https://schemas.test/{Guid.NewGuid():N}"));
        using var instance = JsonDocument.Parse(json);
        return schema.Evaluate(instance.RootElement, new EvaluationOptions());
    }
}
