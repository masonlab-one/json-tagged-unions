# Troubleshooting and FAQ

_Step 8 of 8 in the [reading order](README.md#reading-order)._

Answers to the problems people hit first. Each links to the page with the full detail.

## "JSON value type 'Object' is ambiguous for union type"

System.Text.Json's own union converter read the union: the tag converter is not attached. Check that the union has
`[JsonConverter(typeof(YourConverter))]`, or that the converter is in `JsonSerializerOptions.Converters`. MLJU008 warns
when a tagged union has neither.

## The converter class fails to compile: "does not implement inherited abstract member"

The source generator wrote nothing for it. Look for an MLJU error on the converter (MLJU002 not partial, MLJU004 two
cases of one kind, ...). The generator skips converters with problems so the error points at the cause.

## "JsonTypeInfo metadata for type 'Cat' was not provided"

A `JsonSerializerContext` lacks a case type. Add `[JsonSerializable(typeof(Cat))]`. See
[Source generation and Native AOT](flows/source-generation-and-aot.md).

## "Unknown 'kind' value 'Dog' ... Expected one of: 'cat', 'dog'"

The writer and reader use different naming policies. Default tags follow `PropertyNamingPolicy`; name the case with
`[JsonUnionCase]` to fix its tag whatever the policy, or set `PropertyNameCaseInsensitive`.

## My generic union's tag is "T"

That is deliberate: the tag names the case, not the type argument, so `Result<Order>` and `Result<Invoice>` share a wire
format. C# does not allow `typeof(T)` in an attribute, so this version cannot rename a type-parameter case.

## My union is `{}` in the OpenAPI document

Microsoft.AspNetCore.OpenApi cannot see inside a custom converter. Install MasonLab.Json.TaggedUnions.OpenApi and call
`options.AddTaggedUnions()` in `AddOpenApi`. See [OpenAPI schemas](flows/openapi-schemas.md).

## My union has `oneOf` but no discriminator, or `anyOf`

A union with a string, number, Boolean or array case gets no discriminator: those values carry no tag property. A case
of unknown shape (`JsonElement`, `object`) matches any value, so the union becomes `anyOf`. Both are deliberate; see
[OpenAPI schemas](flows/openapi-schemas.md#mixed-unions-get-no-discriminator).

## The tags in the document differ from the ones my controllers send

The naming policy is set only through `AddJsonOptions`, which the OpenAPI document does not read. Set it with
`ConfigureHttpJsonOptions` as well. See
[Apps with controllers](flows/openapi-schemas.md#apps-with-controllers).

## Why do I declare the converter class myself?

System.Text.Json's source generator cannot see code that another generator writes. A class you declare is visible to
it, so a `JsonSerializerContext` can create the converter without reflection.

## Should I use a closed hierarchy instead?

If you own every case type and they can share a base type, a `closed` hierarchy with
`[JsonPolymorphic(InferClosedTypePolymorphism = true)]` gives a `$type` discriminator with no extra package. Unions
fit unrelated types, types from other assemblies, and mixes of objects and primitives.

---

<!-- nav -->
- Previous: [API reference](reference.md)
- [Documentation home](README.md)
