# Source generation and Native AOT

_Step 4 of 7 in the [reading order](../README.md#reading-order)._

How tagged unions work with a `JsonSerializerContext`, and what to list in it.

## Example

```csharp
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(Shape))]
[JsonSerializable(typeof(Circle))]   // case types: see below
[JsonSerializable(typeof(Square))]
public sealed partial class AppJsonContext : JsonSerializerContext;

string json = JsonSerializer.Serialize((Shape)new Circle(2), AppJsonContext.Default.Shape);
// {"kind":"circle","radius":2}
```

## When it runs

At build time, two source generators run side by side: this package's, which writes the tag converter's methods, and
System.Text.Json's, which writes the context.

## Flow

```mermaid
sequenceDiagram
    participant Code as Your code
    participant Ours as Tag converter generator
    participant Stj as System.Text.Json generator
    participant Run as Run time
    Code->>Ours: partial class ShapeJsonConverter
    Ours-->>Code: Read and Write methods
    Code->>Stj: [JsonSerializable(typeof(Shape))]
    Stj-->>Code: context creates ShapeJsonConverter for Shape
    Note over Stj: stops at a type with a converter
    Run->>Run: converter asks the options for Circle and Square metadata
```

## Steps

1. System.Text.Json's generator sees `[JsonConverter(typeof(ShapeJsonConverter))]` and emits code that creates your
   converter. That is why the converter is a class you declare: a generator cannot see another generator's output.
2. It does not look inside a type that has a converter, so it generates no metadata for the union's case types.
3. At run time the converter asks the options for each case's metadata. List each case type with
   `[JsonSerializable]`, or make sure another listed type reaches it. The analyzer reports a missing one (MLJU009).

## Native AOT

The generated converter uses no reflection: it matches cases with C# patterns and reads metadata through the options.
The package is marked `IsAotCompatible`, and its repository publishes a Native AOT sample with trim and AOT warnings
treated as errors on every change. Set `JsonSerializerIsReflectionEnabledByDefault` to `false` in AOT apps to catch a
missing context entry early.

## Failure modes

- `JsonTypeInfo metadata for type 'Circle' was not provided by TypeInfoResolver`: add `[JsonSerializable(typeof(Circle))]`.
- MLJU009 for a type you register in another context combined through `JsonTypeInfoResolver.Combine`: suppress it on
  that context.

---

<!-- nav -->
- Previous: [Read tagged JSON](read-tagged-json.md)
- [Documentation home](../README.md)
- Next: [Read tags only](read-tags-only.md)
