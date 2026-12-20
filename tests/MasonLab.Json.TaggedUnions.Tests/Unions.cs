using System.Text.Json.Serialization;

namespace MasonLab.Json.TaggedUnions.Tests;

public sealed record Cat(string Name, int Lives);

public sealed record Dog(string Name, bool GoodBoy);

public sealed record Sensor(string Id, double Celsius);

public sealed record Order(int Number, decimal Total);

public sealed record Failure(string Code, string Message);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Strict(string Value);

public sealed record Loose(string Value);

public abstract record Shape(string Label);

public sealed record Circle(string Label, double Radius) : Shape(Label);

public sealed record Box<T>(T Content);

/// <summary>Two object cases, tag "kind", one tag named.</summary>
[JsonUnionTag("kind")]
[JsonUnionCase(typeof(Cat), "cat")]
[JsonConverter(typeof(PetJsonConverter))]
public union Pet(Cat, Dog);

/// <summary>Default "$type" tag.</summary>
[JsonUnionTag]
[JsonConverter(typeof(AnimalJsonConverter))]
public union Animal(Cat, Dog);

/// <summary>Primitive cases next to an object case.</summary>
[JsonUnionTag]
[JsonConverter(typeof(ReadingJsonConverter))]
public union Reading(int, string, bool, Sensor, int[]);

/// <summary>A tagged union nested in another, with a different tag property.</summary>
[JsonUnionTag("type")]
[JsonConverter(typeof(InnerJsonConverter))]
public union Inner(Cat, Dog);

/// <summary>An untagged union of primitives.</summary>
public union Scalar(long, string);

[JsonUnionTag("kind")]
[JsonConverter(typeof(OuterJsonConverter))]
public union Outer(Inner, Sensor, Scalar);

/// <summary>A generic union: the type-parameter case is tagged "T".</summary>
[JsonUnionTag]
[JsonUnionCase(typeof(Failure), "failure")]
[JsonConverter(typeof(ResultJsonConverter<>))]
public union Result<T>(T, Failure);

[JsonUnionTag]
[JsonConverter(typeof(CheckedJsonConverter))]
public union Checked(Strict, Loose);

/// <summary>A base type and a derived type as cases: the derived one must match first.</summary>
[JsonUnionTag]
[JsonConverter(typeof(DrawingJsonConverter))]
public union Drawing(Shape, Circle);

[JsonUnionTag]
[JsonConverter(typeof(MaybeJsonConverter))]
public union Maybe(int?, Sensor);

[JsonUnionTag]
[JsonConverter(typeof(BoxedJsonConverter))]
public union Boxed(Box<int>, Sensor);

public static partial class Holder
{
    public sealed partial class NestedPetJsonConverter : JsonTaggedUnionConverter<NestedPet>;

    [JsonUnionTag]
    [JsonConverter(typeof(NestedPetJsonConverter))]
    public union NestedPet(Cat, Dog);
}

/// <summary>No converter: the tag is read through the classifier only.</summary>
[JsonUnionTag("kind")]
[JsonUnionCase(typeof(Dog), "dog")]
[JsonUnion(TypeClassifier = typeof(JsonUnionTagClassifier))]
public union ReadOnlyPet(Cat, Dog, string);

public sealed partial class PetJsonConverter : JsonTaggedUnionConverter<Pet>;
public sealed partial class AnimalJsonConverter : JsonTaggedUnionConverter<Animal>;
public sealed partial class ReadingJsonConverter : JsonTaggedUnionConverter<Reading>;
public sealed partial class InnerJsonConverter : JsonTaggedUnionConverter<Inner>;
public sealed partial class OuterJsonConverter : JsonTaggedUnionConverter<Outer>;
// The converter's type parameter need not share the union's name: the tag stays "T".
public sealed partial class ResultJsonConverter<TValue> : JsonTaggedUnionConverter<Result<TValue>>;
public sealed partial class CheckedJsonConverter : JsonTaggedUnionConverter<Checked>;
public sealed partial class DrawingJsonConverter : JsonTaggedUnionConverter<Drawing>;
public sealed partial class MaybeJsonConverter : JsonTaggedUnionConverter<Maybe>;
public sealed partial class BoxedJsonConverter : JsonTaggedUnionConverter<Boxed>;

/// <summary>A union declared elsewhere, tagged from its converter, which is registered on the options.</summary>
#pragma warning disable MLJU100 // The converter is added to JsonSerializerOptions.Converters, which the analyzer cannot see.
public union Foreign(Cat, Dog);
#pragma warning restore MLJU100

[JsonUnionTag("species")]
[JsonUnionCase(typeof(Cat), "feline")]
public sealed partial class ForeignJsonConverter : JsonTaggedUnionConverter<Foreign>;

public sealed record Owner(string Name, Pet Pet, Result<Order> LastOrder);
