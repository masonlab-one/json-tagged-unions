# Read tagged JSON

_Step 3 of 8 in the [reading order](../README.md#reading-order)._

How the generated converter picks the case when System.Text.Json deserializes a union.

## Example

```csharp
JsonSerializer.Deserialize<Pet>("""{"Name":"Rex","GoodBoy":true,"kind":"Dog"}""");  // Dog
JsonSerializer.Deserialize<Reading>("42");                                           // int
JsonSerializer.Deserialize<Pet>("""{"kind":"cow"}""");
// JsonException: Unknown 'kind' value 'cow' for union 'Pet'. Expected one of: 'cat', 'Dog'.
```

## When it runs

Every time System.Text.Json reads a value of the union type. System.Text.Json hands the converter a complete JSON
value, even when it reads a stream in small buffers, so the tag can be found wherever it is.

## Flow

```mermaid
flowchart TD
    A["Read"] --> B{"JSON token"}
    B -- "null" --> N["nullable case, or the default union"]
    B -- "object" --> S["scan the object's own properties for the tag"]
    S --> F{"Tag found?"}
    F -- "no" --> E1["JsonException: no tag property"]
    F -- "yes, not a string" --> E2["JsonException: must be a string"]
    F -- "yes" --> M{"A case has this tag?"}
    M -- "no" --> E3["JsonException: unknown tag, expected ..."]
    M -- "yes" --> R["read the object as that case"]
    B -- "string, number, Boolean, array" --> K{"A case of that kind?"}
    K -- "yes" --> R2["read it as that case"]
    K -- "no" --> FB{"A case of unknown shape?"}
    FB -- "yes" --> R3["read it as that case"]
    FB -- "no" --> E4["JsonException: no case reads a JSON ..."]
```

## Steps

1. For an object, the converter scans a copy of the reader for the tag property at the object's own level. Nested
   objects with a property of the same name are skipped.
2. The tag is compared with each tagged case's tag (ordinal; ignoring case when `PropertyNameCaseInsensitive` is set).
3. The object, tag included, is read with the case's own contract. The tag is an unknown property to the case, which
   System.Text.Json ignores. The tag is removed first when the case would reject it: a case with
   `JsonUnmappedMemberHandling.Disallow`, a dictionary, or a nested union.
4. Any other token goes to the one case written as that kind of value. Untagged cases of one kind are a build error
   (MLJU004), so there is never a choice to make.

## Nested and generic unions

- A union case that is itself a union is read with that union's own converter. If both are tagged, use different
  tag properties (MLJU005): `{"kind":"Inner","type":"Cat",...}`.
- A type-parameter case is tagged `T`. When the type argument is a primitive, its values are written untagged and read
  by token.

## Failure modes

| Message | Cause |
| --- | --- |
| `The JSON object for union 'Pet' has no 'kind' property.` | An object without the tag. |
| `The 'kind' property of union 'Pet' must be a string` | The tag is a number, object or null. |
| `Unknown 'kind' value 'cow' for union 'Pet'. Expected one of: ...` | No case has that tag (check the naming policy). |
| `No case of union 'Pet' reads a JSON number.` | The token kind matches no case. |

---

<!-- nav -->
- Previous: [Write tagged JSON](write-tagged-json.md)
- [Documentation home](../README.md)
- Next: [Source generation and Native AOT](source-generation-and-aot.md)
