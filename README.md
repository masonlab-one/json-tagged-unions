<p align="center"><img src="https://raw.githubusercontent.com/masonlab-one/json-tagged-unions/main/assets/logo.png" alt="MasonLab" width="96"></p>

# MasonLab.Json.TaggedUnions

[![CI](https://github.com/masonlab-one/json-tagged-unions/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/masonlab-one/json-tagged-unions/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/MasonLab.Json.TaggedUnions?label=NuGet)](https://www.nuget.org/packages/MasonLab.Json.TaggedUnions)
[![NuGet downloads](https://img.shields.io/nuget/dt/MasonLab.Json.TaggedUnions?label=downloads)](https://www.nuget.org/packages/MasonLab.Json.TaggedUnions)
[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com/)
[![License: MIT OR Apache-2.0](https://img.shields.io/badge/license-MIT%20OR%20Apache--2.0-blue)](https://github.com/masonlab-one/json-tagged-unions#licence)
[![Docs](https://img.shields.io/badge/docs-docs.masonlab.one-2563EB)](https://docs.masonlab.one/packages/json-tagged-unions/)

Tagged JSON for C# 15 `union` types with System.Text.Json.

.NET 11 serializes a union as its active case, with no type tag. Reading it back works while every case is a different
kind of JSON value, but two record cases are both JSON objects, and System.Text.Json cannot tell which one it is
reading:

```text
System.Text.Json.JsonException: JSON value type 'Object' is ambiguous for union type 'Pet' because multiple case types
can use this value type. Specify a custom type classifier to support deserialization.
```

This package writes a tag into each object case and reads it back, wherever it sits in the object:

```json
{"kind":"cat","Name":"Tom","Lives":9}
```

## Packages

| Package | What it does |
| --- | --- |
| [MasonLab.Json.TaggedUnions](https://www.nuget.org/packages/MasonLab.Json.TaggedUnions) | Writes and reads the tag. Source generator, analyzer, no dependencies beyond System.Text.Json. |
| [MasonLab.Json.TaggedUnions.OpenApi](https://www.nuget.org/packages/MasonLab.Json.TaggedUnions.OpenApi) | Describes tagged unions in ASP.NET Core OpenAPI documents: `oneOf`, tag properties, discriminators. |

## Install

```bash
dotnet add package MasonLab.Json.TaggedUnions
```

Targets .NET 11 (C# unions and the System.Text.Json union contract are new in .NET 11). Native AOT and trimming safe.
No dependencies beyond System.Text.Json. The package carries a source generator and an analyzer.

## Use

Give the union a tag and a converter, and declare the converter as an empty partial class. The source generator writes
its body.

```csharp
using System.Text.Json.Serialization;
using MasonLab.Json.TaggedUnions;

[JsonUnionTag("kind")]                     // the tag property; default "$type"
[JsonUnionCase(typeof(Cat), "cat")]        // optional; default is the type name, after the naming policy
[JsonConverter(typeof(PetJsonConverter))]
public union Pet(Cat, Dog);

public sealed partial class PetJsonConverter : JsonTaggedUnionConverter<Pet>;

public sealed record Cat(string Name, int Lives);
public sealed record Dog(string Name, bool GoodBoy);
```

```csharp
string json = JsonSerializer.Serialize<Pet>(new Dog("Rex", true));
// {"kind":"Dog","Name":"Rex","GoodBoy":true}

Pet pet = JsonSerializer.Deserialize<Pet>("""{"Name":"Tom","Lives":9,"kind":"cat"}""");
// pet.Value is Cat { Name = Tom, Lives = 9 }
```

What it does:

- **Object cases** get the tag as their first property. Reading finds it anywhere in the object, also when a stream is
  read in small buffers.
- **Other cases** (string, number, Boolean, array) are written as they are and picked by the JSON token, so
  `union Reading(int, string, Sensor)` writes `42`, `"n/a"` or `{"$type":"Sensor",...}`.
- **Generic unions**: `union Result<T>(T, Problem)` tags the `T` case as `"T"`, so the wire format does not change with
  the type argument. Declare `ResultJsonConverter<T> : JsonTaggedUnionConverter<Result<T>>` and use
  `[JsonConverter(typeof(ResultJsonConverter<>))]`.
- **Nested unions** work: a tagged union inside another keeps both tags when they use different property names.
- **Naming policies** convert default tags (`Dog` becomes `dog` under camelCase); names given in `[JsonUnionCase]` and
  the tag property are written exactly as given.
- **Errors say what is wrong:** `Unknown 'kind' value 'cow' for union 'Pet'. Expected one of: 'cat', 'Dog'.`
- **Source generation and Native AOT:** the converter is plain generated code, used by reflection-based and
  `JsonSerializerContext` serialization alike.

### Unions you cannot change

Put the attributes on the converter instead of the union, and register the converter on the options:

```csharp
[JsonUnionTag("species")]
public sealed partial class ForeignPetJsonConverter : JsonTaggedUnionConverter<ThirdParty.Pet>;

var options = new JsonSerializerOptions { Converters = { new ForeignPetJsonConverter() } };
```

### Read tags only

To read tagged JSON with System.Text.Json's own union converter and write untagged JSON, use the classifier:

```csharp
[JsonUnionTag("kind")]
[JsonUnion(TypeClassifier = typeof(JsonUnionTagClassifier))]
public union IncomingPet(Cat, Dog);
```

### OpenAPI

ASP.NET Core describes a union with a custom converter as `{}`. Add the OpenAPI package and one call:

```bash
dotnet add package MasonLab.Json.TaggedUnions.OpenApi
```

```csharp
using MasonLab.Json.TaggedUnions.OpenApi;

builder.Services.AddOpenApi(options => options.AddTaggedUnions());
```

`Pet` then becomes `oneOf` the components `PetCat` and `PetDog`, each the tag property (`kind`, a required string with
one value) plus the case type's own schema, and a discriminator maps `cat` and `dog` to them. The `Cat` and `Dog`
components stay untagged. A union with string, number, Boolean or array cases gets `oneOf` without a discriminator, as
those values carry no tag. Details:
[OpenAPI schemas](https://github.com/masonlab-one/json-tagged-unions/blob/main/docs/flows/openapi-schemas.md).

Using controllers? ASP.NET Core builds the document from `ConfigureHttpJsonOptions`, not from
`AddControllers().AddJsonOptions(...)`. Set a naming policy or a union converter in both, or the tags in the document
can differ from the tags your controllers send. See
[Apps with controllers](https://docs.masonlab.one/packages/json-tagged-unions/openapi-schemas/#apps-with-controllers).

### Analyzer

| Id | Severity | When |
| --- | --- | --- |
| MLJU001 | Error | A tag converter's type argument is not a union. |
| MLJU002 | Error | A tag converter is not `partial`. |
| MLJU003 | Error | Two cases use the same tag. |
| MLJU004 | Error | Two untagged cases are the same kind of JSON value (`int` and `long`). |
| MLJU005 | Error | A case writes its own property with the tag's name (a `[JsonPolymorphic]` type, a nested tagged union). |
| MLJU006 | Error | `[JsonUnionCase]` names a type that is not a case. |
| MLJU007 | Error | An empty tag or tag property name. |
| MLJU008 | Warning | A union has `[JsonUnionTag]` but no tag converter or classifier. |
| MLJU009 | Warning | A `JsonSerializerContext` reaches a tagged union but lacks metadata for one of its case types. |
| MLJU100 | Warning | An untagged union has two cases that System.Text.Json cannot tell apart when reading. |

Full documentation: [docs.masonlab.one/packages/json-tagged-unions](https://docs.masonlab.one/packages/json-tagged-unions/).

## Why not a closed hierarchy?

A C# `closed` record hierarchy with `[JsonPolymorphic]` already writes a `$type` discriminator, and is the right choice
when you own every case type and they share a base. A union fits when the cases are unrelated types, types from other
assemblies, or a mix of objects and primitives (`union Reading(int, string, Sensor)`). System.Text.Json writes those
untagged by design; this package adds the tag for APIs and stored documents that need one.

## Contributing

Issues and pull requests are welcome; see
[CONTRIBUTING.md](https://github.com/masonlab-one/json-tagged-unions/blob/main/CONTRIBUTING.md). Run `dotnet test`
before opening a pull request; the build treats warnings as errors.

## Licence

Dual-licensed under [MIT](https://github.com/masonlab-one/json-tagged-unions/blob/main/LICENSE-MIT) or
[Apache-2.0](https://github.com/masonlab-one/json-tagged-unions/blob/main/LICENSE-APACHE), at your option.
