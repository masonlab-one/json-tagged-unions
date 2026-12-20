# Write tagged JSON

_Step 2 of 7 in the [reading order](../README.md#reading-order)._

What the generated converter does when System.Text.Json serializes a union, and how each tag is named.

## Example

```csharp
[JsonUnionTag]                                  // tag property "$type"
[JsonConverter(typeof(ReadingJsonConverter))]
public union Reading(int, string, Sensor, int[]);

public sealed partial class ReadingJsonConverter : JsonTaggedUnionConverter<Reading>;
public sealed record Sensor(string Id, double Celsius);

JsonSerializer.Serialize<Reading>(42);                  // 42
JsonSerializer.Serialize<Reading>("n/a");               // "n/a"
JsonSerializer.Serialize<Reading>(new[] { 1, 2 });      // [1,2]
JsonSerializer.Serialize<Reading>(new Sensor("t1", 21.5));
// {"$type":"Sensor","Id":"t1","Celsius":21.5}
```

## When it runs

Every time System.Text.Json writes a value of the union type: as the root value, a property, a list element or a
dictionary value.

## Flow

```mermaid
flowchart TD
    A["Write(union)"] --> B{"Active case?"}
    B -- "none (default union)" --> N["write null"]
    B -- "untagged case" --> U["serialize the case as it is"]
    B -- "tagged case" --> E["serialize the case with its own contract"]
    E --> O{"JSON object?"}
    O -- "no" --> U2["write the value as it is"]
    O -- "yes" --> T["write the tag first, then the case's properties"]
    T --> C{"Case already wrote the tag property?"}
    C -- "yes" --> X["JsonException"]
    C -- "no" --> D["done"]
```

## Steps

1. The converter matches the union's value against its cases. A case type that derives from another case type is
   matched first, and type-parameter cases last.
2. An untagged case (string, number, Boolean, array) is serialized with its own contract.
3. A tagged case is serialized with its own contract. If the result is an object, the converter writes
   `{"<tag property>":"<tag>", ...the case's properties...}`. If it is not (a type parameter bound to `int`, a custom
   converter that writes a string), it is written as it is.

## Naming tags

| Case | Tag | Naming policy applied |
| --- | --- | --- |
| `[JsonUnionCase(typeof(Cat), "cat")]` | `cat` | No |
| `Dog` | `Dog` | Yes: `dog` under camelCase |
| `Box<int>` | `Box` | Yes |
| `T` in `union Result<T>(T, Problem)` | `T` | Yes: `t` under camelCase |

The tag property name is written exactly as given. Two cases may not share a tag (MLJU003); if a naming policy makes two
default tags equal, the first use of those options throws `InvalidOperationException`.

## Options

- `JsonSerializerOptions.PropertyNamingPolicy` converts default tags and the case's own properties.
- `WriteIndented` and the other writer options apply to the whole object, tag included.

## Failure modes

- A case type writes a property with the tag's name: `JsonException` at write time. The analyzer catches the common
  causes (MLJU005); pick another tag property.

---

<!-- nav -->
- Previous: [Getting started](../getting-started.md)
- [Documentation home](../README.md)
- Next: [Read tagged JSON](read-tagged-json.md)
