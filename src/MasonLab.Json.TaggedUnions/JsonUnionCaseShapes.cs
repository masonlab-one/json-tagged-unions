using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;

namespace MasonLab.Json.TaggedUnions;

/// <summary>Works out at run time which JSON values a case type is written as.</summary>
internal static class JsonUnionCaseShapes
{
    private const int MaxUnionDepth = 8;

    private static readonly HashSet<Type> StringTypes =
    [
        typeof(string), typeof(char), typeof(Guid), typeof(DateTime), typeof(DateTimeOffset), typeof(DateOnly),
        typeof(TimeOnly), typeof(TimeSpan), typeof(Uri), typeof(Version), typeof(byte[]),
    ];

    private static readonly HashSet<Type> NumberTypes =
    [
        typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long),
        typeof(ulong), typeof(float), typeof(double), typeof(decimal), typeof(Half), typeof(Int128), typeof(UInt128),
    ];

    public static JsonUnionCaseShape Of(Type type, JsonSerializerOptions options) => Of(type, options, 0);

    private static JsonUnionCaseShape Of(Type type, JsonSerializerOptions options, int depth)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (StringTypes.Contains(type))
        {
            return JsonUnionCaseShape.String;
        }

        if (NumberTypes.Contains(type))
        {
            return JsonUnionCaseShape.Number;
        }

        if (type == typeof(bool))
        {
            return JsonUnionCaseShape.Boolean;
        }

        if (type.IsEnum)
        {
            return JsonUnionCaseShape.Number | JsonUnionCaseShape.String;
        }

        if (type == typeof(object) || type == typeof(JsonElement) || type == typeof(JsonDocument) || type == typeof(JsonNode))
        {
            return JsonUnionCaseShape.Any;
        }

        var typeInfo = options.GetTypeInfo(type);
        return typeInfo.Kind switch
        {
            JsonTypeInfoKind.Object or JsonTypeInfoKind.Dictionary => JsonUnionCaseShape.Object,
            JsonTypeInfoKind.Enumerable => JsonUnionCaseShape.Array,
            JsonTypeInfoKind.Union when depth < MaxUnionDepth && typeInfo.UnionCases is { } cases =>
                cases.Aggregate(JsonUnionCaseShape.None, (shape, unionCase) => shape | Of(unionCase.CaseType, options, depth + 1)),
            _ => JsonUnionCaseShape.Any,
        };
    }
}
