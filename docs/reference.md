# API reference

_Step 6 of 7 in the [reading order](README.md#reading-order)._

Every public type, attribute and diagnostic, and the behaviour you can rely on.

## Types

```mermaid
classDiagram
    class JsonUnionTagAttribute {
        +string PropertyName
        +const DefaultPropertyName = "$type"
    }
    class JsonUnionCaseAttribute {
        +Type CaseType
        +string Tag
    }
    class JsonTaggedUnionConverter~TUnion~ {
        <<abstract>>
    }
    class JsonUnionTagClassifier
    class JsonUnionTagMap
    JsonConverter~TUnion~ <|-- JsonTaggedUnionConverter~TUnion~
    JsonTypeClassifierFactory <|-- JsonUnionTagClassifier
    JsonTaggedUnionConverter~TUnion~ ..> JsonUnionTagMap : generated code uses
    JsonUnionTagClassifier ..> JsonUnionTagMap : uses
```

| Type | What it is |
| --- | --- |
| `JsonUnionTagAttribute` | On a union or a tag converter: turns tagging on. `PropertyName` is the tag property, `$type` by default. |
| `JsonUnionCaseAttribute` | On a union or a tag converter, once per case: `(typeof(Cat), "cat")` names a case's tag. |
| `JsonTaggedUnionConverter<TUnion>` | Base class of your partial tag converter. The source generator writes `Read` and `Write`. |
| `JsonUnionTagClassifier` | A `JsonTypeClassifierFactory` that reads tags of unions with `[JsonUnionTag]`, for read-only use. |
| `JsonUnionTagMap` | Shared reading and writing steps behind the converters and the classifier. Hidden from IntelliSense; not needed in application code. |

## Rules you can rely on

- The tag is the first property written. It is found anywhere when reading.
- Only cases that can be JSON objects carry a tag. Other cases are picked by their JSON token kind, and each token kind
  belongs to at most one case.
- Attributes on the converter win over attributes on the union.
- Default tags are the case type's name without generic arity (`Box<int>` is `Box`), or the union's type-parameter
  name, converted by `PropertyNamingPolicy`. Named tags and the tag property are used exactly as written.
- With `PropertyNameCaseInsensitive`, tags match ignoring case.
- JSON `null` reads as the union's nullable case (`int?`) if it has one, or else the default union. A default union is
  written as `null`.
- Unknown, missing and non-string tags throw `JsonException`, never another case.

## Diagnostics

| Id | Severity | Message (shortened) | Fix |
| --- | --- | --- | --- |
| MLJU001 | Error | `'X' is not a union type` | Use a C# `union` as the converter's type argument. |
| MLJU002 | Error | `Converter 'X' is not partial` | Add `partial` to the converter and every type containing it. |
| MLJU003 | Error | `Cases 'A' and 'B' both use the tag 't'` | Name one with `[JsonUnionCase]`. |
| MLJU004 | Error | `Cases 'A' and 'B' are both written as a JSON number` | Wrap one in a record, or drop one. |
| MLJU005 | Error | `Case 'A' writes its own '$type' property` | Choose another tag property. |
| MLJU006 | Error | `'X' is not a case of union 'U'` | Fix the type in `[JsonUnionCase]`. |
| MLJU007 | Error | Empty tag or tag property name | Give a non-empty name. |
| MLJU008 | Warning | `Union 'U' has [JsonUnionTag] but no tag converter or classifier` | Declare a tag converter and add `[JsonConverter]`. |
| MLJU009 | Warning | `Context 'C' ... has no metadata for its case type 'X'` | Add `[JsonSerializable(typeof(X))]`. |
| MLJU100 | Warning | `Cases 'A' and 'B' are both read from a JSON object` | Tag the union, or set a type classifier. |

MLJU100 cannot see converters or classifiers added to `JsonSerializerOptions` in code; suppress it on that union.

## Limits

- `ReferenceHandler.Preserve` is not supported for tagged cases.
- A tagged case is written through an intermediate `JsonElement`, which costs one extra copy of that case.
- Enum cases count as both string and number, since a string-enum converter may be set on the options.

---

<!-- nav -->
- Previous: [Read tags only](flows/read-tags-only.md)
- [Documentation home](README.md)
- Next: [Troubleshooting and FAQ](troubleshooting.md)
