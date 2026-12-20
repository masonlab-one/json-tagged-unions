using System.Text.Json;
using System.Text.Json.Serialization;
using MasonLab.Json.TaggedUnions;

// Runs the main paths under Native AOT and exits non-zero on the first mismatch.
var failures = 0;

Check("object case", JsonSerializer.Serialize((Shape)new Circle(2), AppJsonContext.Default.Shape), """{"kind":"circle","radius":2}""");
Check("other object case", JsonSerializer.Serialize((Shape)new Square(3), AppJsonContext.Default.Shape), """{"kind":"square","side":3}""");
Check("tag last", JsonSerializer.Deserialize("""{"side":3,"kind":"square"}""", AppJsonContext.Default.Shape).Value?.ToString(), "Square { Side = 3 }");
Check("primitive case", JsonSerializer.Serialize((Shape)"none", AppJsonContext.Default.Shape), "\"none\"");
Check("generic object", JsonSerializer.Serialize(new Result<Circle>(new Circle(1)), AppJsonContext.Default.ResultCircle), """{"$type":"t","radius":1}""");
Check("generic value type", JsonSerializer.Serialize(new Result<int>(4), AppJsonContext.Default.ResultInt32), "4");
Check("generic round trip", JsonSerializer.Deserialize("""{"$type":"problem","detail":"x"}""", AppJsonContext.Default.ResultInt32).Value?.ToString(), "Problem { Detail = x }");
Check("read-only classifier", JsonSerializer.Deserialize("""{"radius":5,"kind":"circle"}""", AppJsonContext.Default.Incoming).Value?.ToString(), "Circle { Radius = 5 }");

try
{
    JsonSerializer.Deserialize("""{"kind":"hexagon"}""", AppJsonContext.Default.Shape);
    Fail("unknown tag", "no exception");
}
catch (JsonException error) when (error.Message.Contains("Unknown 'kind' value 'hexagon'", StringComparison.Ordinal))
{
    Console.WriteLine("ok   unknown tag");
}

return failures == 0 ? 0 : 1;

void Check(string name, string? actual, string expected)
{
    if (actual == expected)
    {
        Console.WriteLine($"ok   {name}");
    }
    else
    {
        Fail(name, actual);
    }
}

void Fail(string name, string? actual)
{
    failures++;
    Console.WriteLine($"FAIL {name}: {actual}");
}

public sealed record Circle(double Radius);

public sealed record Square(double Side);

public sealed record Problem(string Detail);

[JsonUnionTag("kind")]
[JsonConverter(typeof(ShapeJsonConverter))]
public union Shape(Circle, Square, string);

public sealed partial class ShapeJsonConverter : JsonTaggedUnionConverter<Shape>;

[JsonUnionTag]
[JsonConverter(typeof(ResultJsonConverter<>))]
public union Result<T>(T, Problem);

public sealed partial class ResultJsonConverter<T> : JsonTaggedUnionConverter<Result<T>>;

[JsonUnionTag("kind")]
[JsonUnion(TypeClassifier = typeof(JsonUnionTagClassifier))]
public union Incoming(Circle, Square);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(Shape))]
[JsonSerializable(typeof(Result<Circle>))]
[JsonSerializable(typeof(Result<int>))]
[JsonSerializable(typeof(Incoming))]
[JsonSerializable(typeof(Circle))]
[JsonSerializable(typeof(Square))]
[JsonSerializable(typeof(Problem))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(int))]
public sealed partial class AppJsonContext : JsonSerializerContext;
