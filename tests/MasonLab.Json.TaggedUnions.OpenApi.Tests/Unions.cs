using System.Text.Json;
using System.Text.Json.Serialization;

namespace MasonLab.Json.TaggedUnions.OpenApi.Tests;

public sealed record Cat(string Name, int Lives);

public sealed record Dog(string Name, bool GoodBoy);

public sealed record GuideDog(string Name, string Handler);

public sealed record Sensor(string Id, double Celsius);

public sealed record Order(int Number, decimal Total);

public sealed record Failure(string Code, string Message);

public sealed record Leaf(int Value);

public sealed record Node(Tree Left, Tree Right);

public sealed record Owner(string Name, Pet Pet);

/// <summary>Every case an object; one tag named, one from the naming policy.</summary>
[JsonUnionTag("kind")]
[JsonUnionCase(typeof(Cat), "cat")]
[JsonConverter(typeof(PetJsonConverter))]
public union Pet(Cat, Dog);

public sealed partial class PetJsonConverter : JsonTaggedUnionConverter<Pet>;

/// <summary>Shares Cat and Dog with Pet, under another tag property and other tags.</summary>
[JsonUnionTag]
[JsonConverter(typeof(AnimalJsonConverter))]
public union Animal(Cat, Dog);

public sealed partial class AnimalJsonConverter : JsonTaggedUnionConverter<Animal>;

/// <summary>A default tag the naming policy changes: GuideDog.</summary>
[JsonUnionTag("kind")]
[JsonConverter(typeof(ServiceJsonConverter))]
public union Service(GuideDog, Cat);

public sealed partial class ServiceJsonConverter : JsonTaggedUnionConverter<Service>;

/// <summary>Number, string and array cases next to an object case.</summary>
[JsonUnionTag]
[JsonConverter(typeof(ReadingJsonConverter))]
public union Reading(int, string, Sensor, int[]);

public sealed partial class ReadingJsonConverter : JsonTaggedUnionConverter<Reading>;

/// <summary>A tagged union nested in another, with a different tag property.</summary>
[JsonUnionTag("type")]
[JsonConverter(typeof(InnerJsonConverter))]
public union Inner(Cat, Dog);

public sealed partial class InnerJsonConverter : JsonTaggedUnionConverter<Inner>;

[JsonUnionTag("kind")]
[JsonConverter(typeof(NestJsonConverter))]
public union Nest(Inner, Sensor);

public sealed partial class NestJsonConverter : JsonTaggedUnionConverter<Nest>;

/// <summary>An untagged union of primitives.</summary>
public union Scalar(long, string);

/// <summary>A nested tagged union next to a nested untagged one.</summary>
[JsonUnionTag("kind")]
[JsonConverter(typeof(OuterJsonConverter))]
public union Outer(Inner, Sensor, Scalar);

public sealed partial class OuterJsonConverter : JsonTaggedUnionConverter<Outer>;

/// <summary>A generic union: the type-parameter case is tagged "T".</summary>
[JsonUnionTag]
[JsonUnionCase(typeof(Failure), "failure")]
[JsonConverter(typeof(ResultJsonConverter<>))]
public union Result<T>(T, Failure);

public sealed partial class ResultJsonConverter<T> : JsonTaggedUnionConverter<Result<T>>;

/// <summary>A union whose case refers back to it.</summary>
[JsonUnionTag("node")]
[JsonConverter(typeof(TreeJsonConverter))]
public union Tree(Leaf, Node);

public sealed partial class TreeJsonConverter : JsonTaggedUnionConverter<Tree>;

/// <summary>A case of unknown JSON shape.</summary>
[JsonUnionTag]
[JsonConverter(typeof(LooseJsonConverter))]
public union Loose(Sensor, JsonElement);

public sealed partial class LooseJsonConverter : JsonTaggedUnionConverter<Loose>;

/// <summary>Reads tags through the classifier and writes untagged JSON: left as Microsoft.AspNetCore.OpenApi describes it.</summary>
[JsonUnionTag("kind")]
[JsonUnion(TypeClassifier = typeof(JsonUnionTagClassifier))]
public union IncomingPet(Cat, Dog);

/// <summary>A union without attributes, tagged by a converter registered on the options.</summary>
#pragma warning disable MLJU100 // The converter is added to JsonSerializerOptions.Converters, which the analyzer cannot see.
public union ForeignPet(Cat, Dog);
#pragma warning restore MLJU100

[JsonUnionTag("species")]
[JsonUnionCase(typeof(Dog), "canine")]
public sealed partial class ForeignPetJsonConverter : JsonTaggedUnionConverter<ForeignPet>;
