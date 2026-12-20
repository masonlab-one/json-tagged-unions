using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace MasonLab.Json.TaggedUnions.Tests;

[JsonSerializable(typeof(Pet))]
[JsonSerializable(typeof(Reading))]
[JsonSerializable(typeof(Result<Order>))]
[JsonSerializable(typeof(Outer))]
[JsonSerializable(typeof(ReadOnlyPet))]
// System.Text.Json stops at a type with a converter, so the tagged unions' case types are listed here (MLJU009).
[JsonSerializable(typeof(Sensor))]
[JsonSerializable(typeof(int[]))]
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(Failure))]
[JsonSerializable(typeof(Inner))]
[JsonSerializable(typeof(Scalar))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public sealed partial class UnionsContext : JsonSerializerContext;

public sealed class SourceGenerationTests
{
    // No reflection fallback: every type must come from the generated context.
    private static readonly JsonSerializerOptions Options = new()
    {
        TypeInfoResolver = UnionsContext.Default,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    [Fact]
    public void Tagged_union_round_trips_through_a_context()
    {
        var json = JsonSerializer.Serialize((Pet)new Dog("Rex", true), UnionsContext.Default.Pet);
        Assert.Equal("""{"kind":"dog","name":"Rex","goodBoy":true}""", json);
        Assert.Equal(new Dog("Rex", true), JsonSerializer.Deserialize(json, UnionsContext.Default.Pet).Value);
    }

    [Fact]
    public void Primitive_and_object_cases_round_trip_through_a_context()
    {
        Assert.Equal(12, JsonSerializer.Deserialize("12", UnionsContext.Default.Reading).Value);
        var sensor = JsonSerializer.Serialize((Reading)new Sensor("t", 2), UnionsContext.Default.Reading);
        Assert.Equal("""{"$type":"sensor","id":"t","celsius":2}""", sensor);
        Assert.Equal(new Sensor("t", 2), JsonSerializer.Deserialize(sensor, UnionsContext.Default.Reading).Value);
    }

    [Fact]
    public void Generic_and_nested_unions_round_trip_through_a_context()
    {
        Result<Order> order = new Order(1, 2m);
        Assert.Equal(order.Value, JsonSerializer.Deserialize(JsonSerializer.Serialize(order, UnionsContext.Default.ResultOrder), UnionsContext.Default.ResultOrder).Value);

        Outer outer = new Inner(new Cat("Tom", 9));
        var json = JsonSerializer.Serialize(outer, UnionsContext.Default.Outer);
        Assert.Equal("""{"kind":"inner","type":"cat","name":"Tom","lives":9}""", json);
        Assert.Equal(new Cat("Tom", 9), Assert.IsType<Inner>(JsonSerializer.Deserialize(json, UnionsContext.Default.Outer).Value).Value);
    }

    [Fact]
    public void The_context_has_metadata_for_every_case_type()
    {
        foreach (var type in new[] { typeof(Cat), typeof(Dog), typeof(Sensor), typeof(Order), typeof(Failure), typeof(Inner), typeof(Scalar) })
        {
            Assert.NotNull(UnionsContext.Default.GetTypeInfo(type));
        }
    }

    [Fact]
    public void Classifier_works_with_a_context()
    {
        var pet = JsonSerializer.Deserialize("""{"name":"Rex","goodBoy":true,"kind":"dog"}""", UnionsContext.Default.ReadOnlyPet);
        Assert.Equal(new Dog("Rex", true), pet.Value);
        Assert.Equal(JsonTypeInfoKind.Union, UnionsContext.Default.ReadOnlyPet.Kind);
    }

    [Fact]
    public void Options_built_on_the_context_resolve_the_converter()
    {
        Assert.Equal("""{"kind":"cat","name":"Tom","lives":9}""", JsonSerializer.Serialize((Pet)new Cat("Tom", 9), Options));
    }
}
