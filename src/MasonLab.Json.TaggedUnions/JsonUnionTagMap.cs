using System.Buffers;
using System.ComponentModel;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace MasonLab.Json.TaggedUnions;

/// <summary>
/// The tags of one union and the reading and writing steps that use them. The generated converters and
/// <see cref="JsonUnionTagClassifier"/> share it; application code does not need it.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class JsonUnionTagMap
{
    private readonly string?[] _names;
    private readonly bool[] _followsNamingPolicy;
    private readonly byte[] _utf8PropertyName;
    private readonly JsonEncodedText _encodedPropertyName;
    private TagSet? _lastTags;

    /// <summary>Creates the map of a union.</summary>
    /// <param name="unionType">The union, named in error messages.</param>
    /// <param name="propertyName">The JSON property that holds the tag.</param>
    /// <param name="names">
    /// One entry per case, in case order: the case's tag, or <see langword="null"/> for a case that is never tagged
    /// (written as a string, number, Boolean or array).
    /// </param>
    /// <param name="followsNamingPolicy">
    /// One entry per case: <see langword="true"/> when the tag is a default name that the naming policy converts.
    /// </param>
    public JsonUnionTagMap(Type unionType, string propertyName, string?[] names, bool[] followsNamingPolicy)
    {
        ArgumentNullException.ThrowIfNull(unionType);
        ArgumentException.ThrowIfNullOrEmpty(propertyName);
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(followsNamingPolicy);
        if (names.Length != followsNamingPolicy.Length)
        {
            throw new ArgumentException("Every case needs a naming-policy entry.", nameof(followsNamingPolicy));
        }

        UnionType = unionType;
        PropertyName = propertyName;
        _names = names;
        _followsNamingPolicy = followsNamingPolicy;
        _utf8PropertyName = Encoding.UTF8.GetBytes(propertyName);
        _encodedPropertyName = JsonEncodedText.Encode(propertyName);
    }

    /// <summary>The union.</summary>
    public Type UnionType { get; }

    /// <summary>The JSON property that holds the tag.</summary>
    public string PropertyName { get; }

    /// <summary>The tag written for a case under the given options, or <see langword="null"/> for an untagged case.</summary>
    /// <param name="caseIndex">The case's position in the union declaration.</param>
    /// <param name="options">The options in use; their naming policy converts default names.</param>
    public string? GetTag(int caseIndex, JsonSerializerOptions options) => TagsFor(options).Tags[caseIndex];

    /// <summary>
    /// Finds the tag in the JSON object at <paramref name="reader"/> and returns the index of the case it names. The
    /// reader is a copy, so the caller's reader does not move.
    /// </summary>
    /// <exception cref="JsonException">The object has no tag, the tag is not a string, or no case has that tag.</exception>
    public int ReadCaseIndex(Utf8JsonReader reader, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected a JSON object for a tagged case of union '{UnionType.Name}', found {reader.TokenType}.");
        }

        var depth = reader.CurrentDepth;
        while (reader.Read() && !(reader.TokenType == JsonTokenType.EndObject && reader.CurrentDepth == depth))
        {
            if (reader.TokenType != JsonTokenType.PropertyName || reader.CurrentDepth != depth + 1)
            {
                continue;
            }

            var isTag = reader.ValueTextEquals(_utf8PropertyName);
            reader.Read();
            if (!isTag)
            {
                reader.Skip();
                continue;
            }

            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException($"The '{PropertyName}' property of union '{UnionType.Name}' must be a string, found {reader.TokenType}.");
            }

            var tag = reader.GetString()!;
            var index = IndexOf(tag, options);
            return index >= 0
                ? index
                : throw new JsonException($"Unknown '{PropertyName}' value '{tag}' for union '{UnionType.Name}'. Expected one of: {KnownTags(options)}.");
        }

        throw new JsonException($"The JSON object for union '{UnionType.Name}' has no '{PropertyName}' property. Expected one of: {KnownTags(options)}.");
    }

    /// <summary>
    /// Reads a tagged case. The tag stays in the JSON the case type sees, unless the case type rejects unknown
    /// properties, is a dictionary or is itself a union: then a copy without the tag is read.
    /// </summary>
    public T? ReadCase<T>(ref Utf8JsonReader reader, JsonTypeInfo<T> typeInfo)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);
        if (!NeedsTagRemoved(typeInfo))
        {
            return JsonSerializer.Deserialize(ref reader, typeInfo);
        }

        using var document = JsonDocument.ParseValue(ref reader);
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            foreach (var property in document.RootElement.EnumerateObject().Where(p => !p.NameEquals(_utf8PropertyName)))
            {
                property.WriteTo(writer);
            }

            writer.WriteEndObject();
        }

        return JsonSerializer.Deserialize(buffer.WrittenSpan, typeInfo);
    }

    /// <summary>
    /// Writes a case. An object gets the tag as its first property; any other JSON value is written as it is.
    /// </summary>
    /// <exception cref="JsonException">The case already writes a property with the tag's name.</exception>
    public void WriteCase<T>(Utf8JsonWriter writer, T value, JsonTypeInfo<T> typeInfo, int caseIndex)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(typeInfo);
        var element = JsonSerializer.SerializeToElement(value, typeInfo);
        var tag = GetTag(caseIndex, typeInfo.Options);
        if (element.ValueKind != JsonValueKind.Object || tag is null)
        {
            element.WriteTo(writer);
            return;
        }

        writer.WriteStartObject();
        writer.WriteString(_encodedPropertyName, tag);
        foreach (var property in element.EnumerateObject())
        {
            if (property.NameEquals(_utf8PropertyName))
            {
                throw new JsonException($"Case '{typeof(T).Name}' of union '{UnionType.Name}' already writes a '{PropertyName}' property. Choose another tag property name in [JsonUnionTag].");
            }

            property.WriteTo(writer);
        }

        writer.WriteEndObject();
    }

    /// <summary>The error for a JSON token that no case of the union reads.</summary>
    public JsonException NoCaseFor(JsonTokenType tokenType) =>
        new($"No case of union '{UnionType.Name}' reads a JSON {Describe(tokenType)}.");

    private static string Describe(JsonTokenType tokenType) => tokenType switch
    {
        JsonTokenType.StartObject => "object",
        JsonTokenType.StartArray => "array",
        JsonTokenType.String => "string",
        JsonTokenType.Number => "number",
        JsonTokenType.True or JsonTokenType.False => "Boolean",
        JsonTokenType.Null => "null",
        _ => tokenType.ToString(),
    };

    private static bool NeedsTagRemoved(JsonTypeInfo typeInfo) =>
        (typeInfo.UnmappedMemberHandling ?? typeInfo.Options.UnmappedMemberHandling) == JsonUnmappedMemberHandling.Disallow
        || typeInfo.Kind is JsonTypeInfoKind.Dictionary or JsonTypeInfoKind.Union;

    private int IndexOf(string tag, JsonSerializerOptions options)
    {
        var tags = TagsFor(options).Tags;
        var comparison = options.PropertyNameCaseInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        for (var i = 0; i < tags.Length; i++)
        {
            if (tags[i] is { } candidate && string.Equals(candidate, tag, comparison))
            {
                return i;
            }
        }

        return -1;
    }

    private string KnownTags(JsonSerializerOptions options) =>
        string.Join(", ", TagsFor(options).Tags.Where(tag => tag is not null).Select(tag => $"'{tag}'"));

    private TagSet TagsFor(JsonSerializerOptions options)
    {
        var last = _lastTags;
        if (last is not null && ReferenceEquals(last.Options, options))
        {
            return last;
        }

        var tags = new string?[_names.Length];
        for (var i = 0; i < tags.Length; i++)
        {
            var name = _names[i];
            tags[i] = name is not null && _followsNamingPolicy[i] && options.PropertyNamingPolicy is { } policy
                ? policy.ConvertName(name)
                : name;
        }

        for (var i = 0; i < tags.Length; i++)
        {
            for (var j = i + 1; j < tags.Length; j++)
            {
                if (tags[i] is not null && string.Equals(tags[i], tags[j], StringComparison.Ordinal))
                {
                    throw new InvalidOperationException($"Two cases of union '{UnionType.Name}' use the tag '{tags[i]}' under these options. Name one with [JsonUnionCase].");
                }
            }
        }

        var set = new TagSet(options, tags);
        _lastTags = set;
        return set;
    }

    private sealed record TagSet(JsonSerializerOptions Options, string?[] Tags);
}
