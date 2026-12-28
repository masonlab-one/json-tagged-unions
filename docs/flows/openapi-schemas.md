# OpenAPI schemas

_Step 6 of 8 in the [reading order](../README.md#reading-order)._

`MasonLab.Json.TaggedUnions.OpenApi` describes tagged unions in the OpenAPI document that Microsoft.AspNetCore.OpenApi
writes: `oneOf` the cases, the tag property on every object case, and a discriminator when every case is an object.

## Example

```bash
dotnet add package MasonLab.Json.TaggedUnions.OpenApi
```

```csharp
using MasonLab.Json.TaggedUnions.OpenApi;

builder.Services.AddOpenApi(options => options.AddTaggedUnions());

[JsonUnionTag("kind")]
[JsonUnionCase(typeof(Cat), "cat")]
[JsonConverter(typeof(PetJsonConverter))]
public union Pet(Cat, Dog);
```

With the web defaults (camelCase) the document holds:

```yaml
Pet:
  type: object
  oneOf:
    - $ref: '#/components/schemas/PetCat'
    - $ref: '#/components/schemas/PetDog'
  discriminator:
    propertyName: kind
    mapping:
      cat: '#/components/schemas/PetCat'
      dog: '#/components/schemas/PetDog'
PetCat:
  allOf:
    - type: object
      required: [kind]
      properties:
        kind: { type: string, const: cat, enum: [cat] }
    - $ref: '#/components/schemas/Cat'
Cat:                       # unchanged: a Cat outside the union has no tag
  type: object
  required: [name, lives]
  properties: { ... }
```

## When it runs

Once per OpenAPI document, while Microsoft.AspNetCore.OpenApi builds the schema of each type it meets. Without
`AddTaggedUnions()` a union with a tag converter is described as `{}`, because System.Text.Json cannot see inside a
custom converter.

## Flow

```mermaid
flowchart TD
    A["schema of a type"] --> B{"converter is a generated tag converter?"}
    B -- "no" --> Z["leave the schema as it is"]
    B -- "yes" --> C["read the tag map: tag property, case types, tags under the app's JSON options"]
    C --> D["for each case: build the case type's schema"]
    D --> E{"tagged and always a JSON object?"}
    E -- "yes" --> F["component UnionCase: allOf [tag property, case schema]"]
    E -- "no" --> G["case schema as it is (numbers: JSON numbers only)"]
    F --> H{"every case tagged?"}
    G --> H
    H -- "yes" --> I["oneOf + type object + discriminator with mapping"]
    H -- "no" --> J{"a case accepts any JSON?"}
    J -- "no" --> K["oneOf, no discriminator"]
    J -- "yes" --> L["anyOf, no discriminator"]
```

## Steps

1. The transformer reads the union's tag map from its generated converter
   (`JsonUnionTagMap.FromConverter(jsonTypeInfo.Converter)`): the tag property, the case types, and each case's tag
   under the options set with `ConfigureHttpJsonOptions`. The tags are the ones the converter writes, naming policy
   included, also when the attributes are on a converter registered in `JsonSerializerOptions.Converters`.
2. Each object case gets a component of its own, named after the union and the case (`PetCat`, `ResultOfOrderOrder`):
   `allOf` a schema with only the tag property, first, and the case type's schema. The tag is a required string with a
   single value.
3. The case type's own component (`Cat`) is never changed. A `Cat` returned on its own carries no tag, and the same
   `Cat` can be a case of two unions with different tag properties or tags (`PetCat` has `kind: cat`, `AnimalCat` has
   `$type: cat`).
4. A case written as a string, number, Boolean or array keeps its own schema. A number case loses the `string`
   alternative that the web defaults add (`AllowReadingFromString`): inside a tagged union a JSON string goes to the
   string case, never to the number case.
5. The union becomes `oneOf` the cases. When every case is an object, it also gets `type: object` and a `discriminator`
   on the tag property with a mapping from each tag to its case component.

## Apps with controllers

ASP.NET Core has two sets of JSON options. Controllers send JSON with the ones from `AddJsonOptions`. The OpenAPI
document is always built from the ones in `ConfigureHttpJsonOptions`, for controllers too. A naming policy set only
through `AddJsonOptions` makes a controller send `"kind":"big_cat"` while the document says `bigCat`.

Give both the same settings:

```csharp
static void ConfigureJson(JsonSerializerOptions json) =>
    json.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;

builder.Services.AddControllers()
    .AddJsonOptions(options => ConfigureJson(options.JsonSerializerOptions));   // what controllers send
builder.Services.ConfigureHttpJsonOptions(options =>
    ConfigureJson(options.SerializerOptions));                                  // what the document describes
```

A converter registered in `JsonSerializerOptions.Converters` also belongs in both. A converter named in
`[JsonConverter]` on the union, and tags given in `[JsonUnionCase]`, are the same everywhere and need nothing extra.

## Mixed unions get no discriminator

`union Reading(int, string, Sensor, int[])` is described as `oneOf` four schemas with no discriminator. The OpenAPI
specification (3.0, 3.1 and 3.2) defines the discriminator as a property name that the payload carries; `42` and
`"n/a"` carry no property, so a discriminator would describe payloads the API never sends. `oneOf` still holds: the
cases are distinct JSON types, and the object case requires its tag.

## OpenAPI versions

| `OpenApiOptions.OpenApiVersion` | Tag property schema |
| --- | --- |
| `OpenApi3_0` | `type: string`, `enum: [cat]` (3.0 has no `const`) |
| `OpenApi3_1` | `type: string`, `const: cat`, `enum: [cat]` |
| `OpenApi3_2` (the default in .NET 11) | as 3.1 |

`enum` is kept in 3.1 and later because some client generators read only `enum`.

## Unions it leaves alone

- Unions read through `JsonUnionTagClassifier`: they are written without tags, so Microsoft.AspNetCore.OpenApi's
  `anyOf` is right for them.
- Unions without a tag converter: System.Text.Json writes them untagged.

## Failure modes

- A case of unknown JSON shape (`JsonElement`, `object`, a case type with its own converter) has the schema `{}`, which
  matches every value. `oneOf` would then never hold, so the union is described as `anyOf`, with no discriminator.
- With schema components switched off (`CreateSchemaReferenceId = _ => null`) the case schemas stay inline and there is
  no discriminator, since a mapping needs components to point to.
- A case type that rejects unknown properties (`JsonUnmappedMemberHandling.Disallow`) or a dictionary case may describe
  `additionalProperties` that do not allow the tag. The converter removes the tag before reading such a case, but a
  JSON Schema validator checks the schema as written.
- A case component named like another type's component (`PetCat` next to a `PetCat` class) shares its id, and the
  document keeps only the first schema registered under it. Rename one of the types.

---

<!-- nav -->
- Previous: [Read tags only](read-tags-only.md)
- [Documentation home](../README.md)
- Next: [API reference](../reference.md)
