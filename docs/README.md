# MasonLab.Json.TaggedUnions documentation

How the packages work, from first install to every flow inside them: MasonLab.Json.TaggedUnions writes and reads the
tags, and MasonLab.Json.TaggedUnions.OpenApi describes them in ASP.NET Core OpenAPI documents. New here? Go to
[Getting started](getting-started.md). The project
[README](https://github.com/masonlab-one/json-tagged-unions#readme) has the short pitch and quick reference.

## Reading order

New to the package? Read [Getting started](getting-started.md) first. It walks the whole journey and links each
step to its flow page; every page ends with links to the previous and next page in this order.

| Step | Page | What it covers |
| --- | --- | --- |
| 1 | [Getting started](getting-started.md) | Start here: install to a tagged union that round-trips, one step at a time. |
| 2 | [Write tagged JSON](flows/write-tagged-json.md) | How each case is written, where the tag goes, and how tags are named. |
| 3 | [Read tagged JSON](flows/read-tagged-json.md) | How the converter finds the tag and picks a case, and the errors it raises. |
| 4 | [Source generation and Native AOT](flows/source-generation-and-aot.md) | Using tagged unions with a `JsonSerializerContext` and under Native AOT. |
| 5 | [Read tags only](flows/read-tags-only.md) | `JsonUnionTagClassifier`: tagged input through System.Text.Json's own union converter. |
| 6 | [OpenAPI schemas](flows/openapi-schemas.md) | `AddTaggedUnions()`: `oneOf`, tag properties and discriminators in ASP.NET Core OpenAPI documents. |
| 7 | [API reference](reference.md) | Every public type and diagnostic, and the behaviour you can rely on. |
| 8 | [Troubleshooting and FAQ](troubleshooting.md) | Fixes for the errors people hit first, and answers to common questions. |

## Terms

- **Union:** a C# 15 `union` type, such as `union Pet(Cat, Dog)`. Each listed type is a **case**.
- **Tag:** a string property written into an object case that names the case, such as `"kind":"cat"`.
- **Tag property:** the name of that property: `$type` unless `[JsonUnionTag("...")]` says otherwise.
- **Tagged case:** a case that can be written as a JSON object (a class, record, struct, dictionary, a type parameter,
  or a type with a custom converter). Only tagged cases carry a tag.
- **Untagged case:** a case written as a string, number, Boolean or array. It is picked by the JSON token.
- **Tag converter:** your empty partial class deriving from `JsonTaggedUnionConverter<TUnion>`; the source generator
  writes its body.
- **Case component:** in an OpenAPI document, the component of one object case of one union (`PetCat`): the tag
  property plus a reference to the case type's own component (`Cat`), which stays untagged.
