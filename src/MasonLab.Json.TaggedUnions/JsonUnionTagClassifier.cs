using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MasonLab.Json.TaggedUnions;

/// <summary>
/// Reads the tag of unions that carry <see cref="JsonUnionTagAttribute"/> through System.Text.Json's own union
/// converter. Use it for a union that cannot be <c>partial</c>, for example to read tagged JSON from another service:
/// it reads tags but does not write them.
/// </summary>
/// <remarks>
/// <para>
/// Register it on one union with <c>[JsonUnion(TypeClassifier = typeof(JsonUnionTagClassifier))]</c>, on options with
/// <see cref="JsonSerializerOptions.TypeClassifiers"/>, or on a source-generated context with
/// <see cref="JsonSourceGenerationOptionsAttribute.TypeClassifiers"/>. A <c>partial</c> union does not need it: the
/// generated converter reads and writes the tag.
/// </para>
/// <para>
/// A JSON object is matched by its tag. Any other JSON value goes to the one case written as that kind of value, or else to
/// a case whose JSON shape is unknown (<c>object</c>, <c>JsonElement</c> or a custom converter).
/// </para>
/// </remarks>
public sealed class JsonUnionTagClassifier : JsonTypeClassifierFactory
{
    /// <inheritdoc />
    public override bool CanClassify(JsonTypeClassifierContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Kind == JsonTypeClassifierKind.Union
            && context.DeclaringType.GetCustomAttribute<JsonUnionTagAttribute>(inherit: false) is not null;
    }

    /// <inheritdoc />
    public override JsonTypeClassifier CreateJsonClassifier(JsonTypeClassifierContext context, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(options);
        var union = context.DeclaringType;
        var tag = union.GetCustomAttribute<JsonUnionTagAttribute>(inherit: false)
            ?? throw new InvalidOperationException($"Union '{union.Name}' has no [JsonUnionTag].");
        var named = union.GetCustomAttributes<JsonUnionCaseAttribute>(inherit: false).ToDictionary(a => a.CaseType, a => a.Tag);

        var caseTypes = context.UnionCases.Select(c => c.CaseType).ToArray();
        var shapes = caseTypes.Select(t => JsonUnionCaseShapes.Of(t, options)).ToArray();
        var names = new string?[caseTypes.Length];
        var followsPolicy = new bool[caseTypes.Length];
        for (var i = 0; i < caseTypes.Length; i++)
        {
            if ((shapes[i] & (JsonUnionCaseShape.Object | JsonUnionCaseShape.Any)) == 0)
            {
                continue;
            }

            followsPolicy[i] = !named.TryGetValue(caseTypes[i], out var explicitTag);
            names[i] = explicitTag ?? DefaultName(union, caseTypes[i]);
        }

        var map = new JsonUnionTagMap(union, tag.PropertyName, names, followsPolicy);
        return (ref Utf8JsonReader reader) => reader.TokenType == JsonTokenType.StartObject
            ? caseTypes[map.ReadCaseIndex(reader, options)]
            : ForToken(reader.TokenType, caseTypes, shapes) ?? throw map.NoCaseFor(reader.TokenType);
    }

    // A type-parameter case is named after the parameter (T), as in the generated converter, so the tag does not depend on
    // the type argument.
    private static string DefaultName(Type union, Type caseType)
    {
        if (union.IsConstructedGenericType)
        {
            var index = Array.IndexOf(union.GetGenericArguments(), caseType);
            if (index >= 0)
            {
                return union.GetGenericTypeDefinition().GetGenericArguments()[index].Name;
            }
        }

        // Box<int> is named "Box", as the generator names it.
        var name = caseType.Name;
        var tick = name.IndexOf('`', StringComparison.Ordinal);
        return tick < 0 ? name : name[..tick];
    }

    private static Type? ForToken(JsonTokenType tokenType, Type[] caseTypes, JsonUnionCaseShape[] shapes)
    {
        var wanted = tokenType switch
        {
            JsonTokenType.StartArray => JsonUnionCaseShape.Array,
            JsonTokenType.String => JsonUnionCaseShape.String,
            JsonTokenType.Number => JsonUnionCaseShape.Number,
            JsonTokenType.True or JsonTokenType.False => JsonUnionCaseShape.Boolean,
            _ => JsonUnionCaseShape.None,
        };

        var index = Array.FindIndex(shapes, shape => (shape & wanted) != 0);
        if (index < 0)
        {
            index = Array.FindIndex(shapes, shape => (shape & JsonUnionCaseShape.Any) != 0);
        }

        return index < 0 ? null : caseTypes[index];
    }
}
