# Getting started

_Step 1 of 8 in the [reading order](README.md#reading-order)._

Start here. This page takes one union from install to JSON that round-trips, and links each step to the page that
explains it in depth.

## Requirements

- .NET 11 SDK and a project targeting `net11.0` (C# unions are new in C# 15).
- System.Text.Json, which ships with .NET.

## The journey

```mermaid
flowchart LR
    S1["1. Install"] --> S2["2. Tag the union"]
    S2 --> S3["3. Declare the converter"]
    S3 --> S4["4. Serialize"]
    S4 --> S5["5. Deserialize"]
    S5 --> S6["6. Add a context for AOT"]
```

## 1. Install

```bash
dotnet add package MasonLab.Json.TaggedUnions
```

## 2. Tag the union

```csharp
using System.Text.Json.Serialization;
using MasonLab.Json.TaggedUnions;

public sealed record Cat(string Name, int Lives);
public sealed record Dog(string Name, bool GoodBoy);

[JsonUnionTag("kind")]
[JsonUnionCase(typeof(Cat), "cat")]
[JsonConverter(typeof(PetJsonConverter))]
public union Pet(Cat, Dog);
```

Without a tag, the analyzer warns (MLJU100) that `Cat` and `Dog` are both JSON objects, which System.Text.Json cannot
tell apart when reading.

## 3. Declare the converter

```csharp
public sealed partial class PetJsonConverter : JsonTaggedUnionConverter<Pet>;
```

The source generator writes its `Read` and `Write` methods when you build. The class is yours, so System.Text.Json's
own source generator can find it too.

## 4. Serialize

```csharp
string json = JsonSerializer.Serialize<Pet>(new Cat("Tom", 9));
// {"kind":"cat","Name":"Tom","Lives":9}
```

The tag is the first property. Details: [Write tagged JSON](flows/write-tagged-json.md).

## 5. Deserialize

```csharp
Pet pet = JsonSerializer.Deserialize<Pet>("""{"Name":"Rex","GoodBoy":true,"kind":"Dog"}""");
Console.WriteLine(pet.Value); // Dog { Name = Rex, GoodBoy = True }
```

The tag may be anywhere in the object. Details: [Read tagged JSON](flows/read-tagged-json.md).

## 6. Add a context for AOT

```csharp
[JsonSerializable(typeof(Pet))]
[JsonSerializable(typeof(Cat))]
[JsonSerializable(typeof(Dog))]
public sealed partial class AppJsonContext : JsonSerializerContext;
```

List the case types too: System.Text.Json stops at a type with a converter. The analyzer reminds you (MLJU009).
Details: [Source generation and Native AOT](flows/source-generation-and-aot.md).

## Where to go next

- Describe tagged unions in an ASP.NET Core OpenAPI document: [OpenAPI schemas](flows/openapi-schemas.md).
- Every public type and diagnostic: [API reference](reference.md).
- Something fails: [Troubleshooting and FAQ](troubleshooting.md).

---

<!-- nav -->
- [Documentation home](README.md)
- Next: [Write tagged JSON](flows/write-tagged-json.md)
