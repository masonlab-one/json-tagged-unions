# Read tags only

_Step 5 of 8 in the [reading order](../README.md#reading-order)._

`JsonUnionTagClassifier` reads tagged JSON through System.Text.Json's own union converter. Use it to consume tagged
JSON from another service while your own output stays untagged, or with no converter class at all.

## Example

```csharp
[JsonUnionTag("kind")]
[JsonUnionCase(typeof(Dog), "dog")]
[JsonUnion(TypeClassifier = typeof(JsonUnionTagClassifier))]
public union IncomingPet(Cat, Dog, string);

JsonSerializer.Deserialize<IncomingPet>("""{"Name":"Rex","GoodBoy":true,"kind":"dog"}"""); // Dog
JsonSerializer.Serialize<IncomingPet>(new Cat("Tom", 9));                                  // {"Name":"Tom","Lives":9}
```

## When it runs

When System.Text.Json's union converter reads a union and asks its type classifier which case the next JSON value is.

## Flow

```mermaid
flowchart LR
    A["System.Text.Json union converter"] --> B["JsonUnionTagClassifier"]
    B --> C{"JSON object?"}
    C -- "yes" --> D["case named by the tag"]
    C -- "no" --> E["case written as that kind of value"]
    D --> F["System.Text.Json reads the case"]
    E --> F
```

## Registering it

- On one union: `[JsonUnion(TypeClassifier = typeof(JsonUnionTagClassifier))]`.
- On options: `options.TypeClassifiers.Add(new JsonUnionTagClassifier())`. It classifies only unions that carry
  `[JsonUnionTag]`.
- On a context: `[JsonSourceGenerationOptions(TypeClassifiers = new[] { typeof(JsonUnionTagClassifier) })]`.

The classifier uses the same tags and errors as the generated converter, so the two read the same JSON.

## Failure modes

- Writing produces no tag. That is by design; use a [tag converter](write-tagged-json.md) to write tags.
- Unions you cannot add attributes to cannot use the classifier; use a tag converter with the attributes on the
  converter instead.

---

<!-- nav -->
- Previous: [Source generation and Native AOT](source-generation-and-aot.md)
- [Documentation home](../README.md)
- Next: [OpenAPI schemas](openapi-schemas.md)
