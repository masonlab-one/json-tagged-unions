using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace MasonLab.Json.TaggedUnions.OpenApi;

/// <summary>
/// Describes a union that has a generated tag converter as <c>oneOf</c> its cases. Each object case becomes a component
/// of its own (<c>allOf</c> the tag property and the case's schema), so the case type's own component stays as the type
/// is written outside the union. When every case is an object, the union also gets a discriminator.
/// </summary>
internal sealed class TaggedUnionSchemaTransformer : IOpenApiSchemaTransformer
{
    // The metadata key Microsoft.AspNetCore.OpenApi reads to move a schema into components.schemas.
    private const string SchemaIdKey = "x-schema-id";

    // The metadata key that marks a union schema, so Microsoft.AspNetCore.OpenApi does not prefix the ids of its anyOf
    // entries with the union's id as it does for the derived types of a polymorphic base.
    private const string SchemaIsUnionKey = "x-schema-is-union";
    private const int MaxUnionDepth = 8;

    // Unions whose schema is being built on this async flow. A recursive union (a case refers back to the union) is left
    // to Microsoft.AspNetCore.OpenApi on the inner visit, which then refers to the union's component.
    private static readonly AsyncLocal<HashSet<Type>?> InProgress = new();

    public async Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var typeInfo = context.JsonTypeInfo;
        if (JsonUnionTagMap.FromConverter(typeInfo.Converter) is not { } map
            || map.CaseTypes.Count == 0
            || map.UnionType != typeInfo.Type)
        {
            return;
        }

        var visiting = InProgress.Value ??= [];
        if (!visiting.Add(map.UnionType))
        {
            return;
        }

        try
        {
            await DescribeAsync(schema, context, map, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            visiting.Remove(map.UnionType);
        }
    }

    private static async Task DescribeAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, JsonUnionTagMap map, CancellationToken cancellationToken)
    {
        var options = context.JsonTypeInfo.Options;
        var unionId = SchemaId(schema);
        var cases = new List<IOpenApiSchema>(map.CaseTypes.Count);
        var mapping = new Dictionary<string, OpenApiSchemaReference>(StringComparer.Ordinal);
        var everyCaseMapped = true;
        var anyCaseUnconstrained = false;
        for (var i = 0; i < map.CaseTypes.Count; i++)
        {
            var caseType = map.CaseTypes[i];
            var caseSchema = await context.GetOrCreateSchemaAsync(caseType, null, cancellationToken).ConfigureAwait(false);
            var tag = map.GetTag(i, options);
            if (tag is null || !IsObject(caseType, options, 0))
            {
                everyCaseMapped = false;
                anyCaseUnconstrained |= IsUnconstrained(caseSchema);
                cases.Add(Untagged(caseSchema));
                continue;
            }

            var tagged = new OpenApiSchema { AllOf = [TagSchema(map.PropertyName, tag), caseSchema] };
            if (unionId is null || context.Document is null)
            {
                // Schema components are switched off: the case stays inline, and a discriminator needs components.
                everyCaseMapped = false;
            }
            else
            {
                var id = unionId + (SchemaId(caseSchema) ?? caseType.Name.Split('`')[0]);
                tagged.Metadata = new Dictionary<string, object> { [SchemaIdKey] = id };
                mapping[tag] = new OpenApiSchemaReference(id, context.Document);
            }

            cases.Add(tagged);
        }

        // oneOf needs every value to match exactly one case. A case of unknown shape ({}) matches everything, so then the
        // union can only be described as anyOf.
        schema.Metadata ??= new Dictionary<string, object>();
        schema.Metadata[SchemaIsUnionKey] = true;
        if (anyCaseUnconstrained)
        {
            schema.OneOf = null;
            schema.AnyOf = cases;
        }
        else
        {
            schema.AnyOf = null;
            schema.OneOf = cases;
        }

        // A discriminator names a property every value carries. Strings, numbers, Booleans and arrays carry none, so a
        // union with such a case keeps oneOf without one.
        if (everyCaseMapped)
        {
            schema.Type = JsonSchemaType.Object;
            schema.Discriminator = new OpenApiDiscriminator { PropertyName = map.PropertyName, Mapping = mapping };
        }
        else
        {
            schema.Type = null;
            schema.Discriminator = null;
        }
    }

    // The tag property as the converter writes it: a required string with exactly one value. "const" is written for
    // OpenAPI 3.1 and later; "enum" for every version, as OpenAPI 3.0 has no "const".
    private static OpenApiSchema TagSchema(string propertyName, string tag) => new()
    {
        Type = JsonSchemaType.Object,
        Required = new HashSet<string>(StringComparer.Ordinal) { propertyName },
        Properties = new Dictionary<string, IOpenApiSchema>(StringComparer.Ordinal)
        {
            [propertyName] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Const = tag,
                Enum = [JsonValue.Create(tag)],
            },
        },
    };

    // Inside a tagged union a number case reads JSON numbers only: the converter sends a JSON string to the string case
    // (or fails), even where the options read numbers from strings. Drop the string alternative so oneOf holds.
    private static IOpenApiSchema Untagged(IOpenApiSchema caseSchema)
    {
        if (caseSchema is not OpenApiSchema { Type: { } type } inline
            || SchemaId(inline) is not null
            || (type & (JsonSchemaType.Integer | JsonSchemaType.Number)) == 0
            || (type & JsonSchemaType.String) == 0)
        {
            return caseSchema;
        }

        var copy = (OpenApiSchema)inline.CreateShallowCopy();
        copy.Type = type & ~JsonSchemaType.String;
        copy.Pattern = null;
        return copy;
    }

    // A schema that accepts any JSON value, such as the one for JsonElement or object.
    private static bool IsUnconstrained(IOpenApiSchema schema) =>
        schema is OpenApiSchema { Type: null, OneOf: null or [], AnyOf: null or [], AllOf: null or [], Enum: null or [], Const: null, Properties: null or { Count: 0 }, Not: null };

    // Whether the case is always written as a JSON object, so the converter always adds the tag.
    private static bool IsObject(Type type, JsonSerializerOptions options, int depth)
    {
        if (depth > MaxUnionDepth)
        {
            return false;
        }

        var typeInfo = options.GetTypeInfo(Nullable.GetUnderlyingType(type) ?? type);
        if (typeInfo.Kind is JsonTypeInfoKind.Object or JsonTypeInfoKind.Dictionary)
        {
            return true;
        }

        if (JsonUnionTagMap.FromConverter(typeInfo.Converter) is { CaseTypes.Count: > 0 } inner)
        {
            return Enumerable.Range(0, inner.CaseTypes.Count)
                .All(i => inner.GetTag(i, options) is not null && IsObject(inner.CaseTypes[i], options, depth + 1));
        }

        return typeInfo is { Kind: JsonTypeInfoKind.Union, UnionCases: { Count: > 0 } cases }
            && cases.All(c => IsObject(c.CaseType, options, depth + 1));
    }

    private static string? SchemaId(IOpenApiSchema schema) =>
        schema is OpenApiSchema { Metadata: { } metadata } && metadata.TryGetValue(SchemaIdKey, out var id) ? id as string : null;
}
