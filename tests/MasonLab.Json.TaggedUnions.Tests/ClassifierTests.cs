using System.Text.Json;
using System.Text.Json.Serialization;

namespace MasonLab.Json.TaggedUnions.Tests;

public sealed class ClassifierTests
{
    [Fact]
    public void Classifier_reads_the_tag_through_the_built_in_union_converter()
    {
        var options = new JsonSerializerOptions();
        Assert.Equal(new Dog("Rex", true), JsonSerializer.Deserialize<ReadOnlyPet>("""{"Name":"Rex","GoodBoy":true,"kind":"dog"}""", options).Value);
        Assert.Equal(new Cat("Tom", 9), JsonSerializer.Deserialize<ReadOnlyPet>("""{"kind":"Cat","Name":"Tom","Lives":9}""", options).Value);
        Assert.Equal("hi", JsonSerializer.Deserialize<ReadOnlyPet>("\"hi\"", options).Value);
    }

    [Fact]
    public void Classifier_writes_no_tag()
    {
        ReadOnlyPet pet = new Cat("Tom", 9);
        Assert.Equal("""{"Name":"Tom","Lives":9}""", JsonSerializer.Serialize(pet));
    }

    [Fact]
    public void Classifier_reports_unknown_tags()
    {
        var error = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ReadOnlyPet>("""{"kind":"cow"}"""));
        Assert.Contains("Unknown 'kind' value 'cow' for union 'ReadOnlyPet'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Classifier_only_claims_unions_with_the_tag_attribute()
    {
        var classifier = new JsonUnionTagClassifier();
        var options = new JsonSerializerOptions();
        options.TypeClassifiers.Add(classifier);
        options.MakeReadOnly(populateMissingResolver: true);

        Assert.NotNull(options.GetTypeInfo(typeof(ReadOnlyPet)).TypeClassifier);
        Assert.Null(options.GetTypeInfo(typeof(Scalar)).TypeClassifier);
    }

    [Fact]
    public void Runtime_shapes_follow_the_contract()
    {
        var options = new JsonSerializerOptions();
        options.MakeReadOnly(populateMissingResolver: true);
        Assert.Equal(JsonUnionCaseShape.Number, JsonUnionCaseShapes.Of(typeof(int?), options));
        Assert.Equal(JsonUnionCaseShape.String, JsonUnionCaseShapes.Of(typeof(Guid), options));
        Assert.Equal(JsonUnionCaseShape.Array, JsonUnionCaseShapes.Of(typeof(List<Cat>), options));
        Assert.Equal(JsonUnionCaseShape.Object, JsonUnionCaseShapes.Of(typeof(Dictionary<string, int>), options));
        Assert.Equal(JsonUnionCaseShape.Number | JsonUnionCaseShape.String, JsonUnionCaseShapes.Of(typeof(Scalar), options));
        Assert.Equal(JsonUnionCaseShape.Number | JsonUnionCaseShape.String, JsonUnionCaseShapes.Of(typeof(JsonTokenType), options));
        Assert.Equal(JsonUnionCaseShape.Any, JsonUnionCaseShapes.Of(typeof(JsonElement), options));
        Assert.Equal(JsonUnionCaseShape.Any, JsonUnionCaseShapes.Of(typeof(Pet), options));
    }
}
