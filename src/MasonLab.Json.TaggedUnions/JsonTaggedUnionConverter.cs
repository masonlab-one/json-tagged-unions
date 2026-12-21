using System.Text.Json.Serialization;

namespace MasonLab.Json.TaggedUnions;

/// <summary>
/// Base class of a tag converter for the union <typeparamref name="TUnion"/>. Declare an empty <c>partial</c> class that
/// derives from it; the package's source generator writes its <c>Read</c> and <c>Write</c> methods.
/// </summary>
/// <typeparam name="TUnion">The C# union the converter reads and writes.</typeparam>
/// <remarks>
/// <para>
/// Put <c>[JsonConverter(typeof(YourConverter))]</c> on the union (for a generic union, the open converter type such as
/// <c>typeof(ResultJsonConverter&lt;&gt;)</c>), or add the converter to
/// <see cref="System.Text.Json.JsonSerializerOptions.Converters"/>. Both reflection-based and source-generated
/// serialization then use it, also under Native AOT.
/// </para>
/// <para>
/// The tag property and case tags come from <see cref="JsonUnionTagAttribute"/> and <see cref="JsonUnionCaseAttribute"/>
/// on the converter, or else on the union. Putting them on the converter lets you tag a union declared elsewhere.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// [JsonUnionTag("kind")]
/// [JsonConverter(typeof(PetJsonConverter))]
/// public union Pet(Cat, Dog);
///
/// public sealed partial class PetJsonConverter : JsonTaggedUnionConverter&lt;Pet&gt;;
/// </code>
/// </example>
public abstract class JsonTaggedUnionConverter<TUnion> : JsonConverter<TUnion>, IJsonUnionTagMapSource
{
    /// <summary>Creates the converter. Generated converters have a public parameterless constructor.</summary>
    protected JsonTaggedUnionConverter()
    {
    }

    /// <summary>
    /// The union's tags. The source generator overrides it; read it through
    /// <see cref="JsonUnionTagMap.FromConverter(JsonConverter)"/>.
    /// </summary>
    protected virtual JsonUnionTagMap? TagMap => null;

    JsonUnionTagMap? IJsonUnionTagMapSource.TagMap => TagMap;
}
