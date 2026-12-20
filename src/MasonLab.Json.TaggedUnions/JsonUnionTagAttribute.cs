namespace MasonLab.Json.TaggedUnions;

/// <summary>
/// Writes a tag property into every object case of a C# union and uses it to pick the case when reading.
/// </summary>
/// <remarks>
/// <para>
/// Declare the union <c>partial</c>: the package's source generator then adds a converter to it, so the tag is written and
/// read with reflection-based and source-generated <see cref="System.Text.Json.JsonSerializerOptions"/> alike.
/// </para>
/// <para>
/// The tag is the first property of the written object. When reading, it may appear anywhere in the object. Cases written
/// as a JSON string, number, Boolean or array carry no tag and are picked by the JSON token, so each of those token kinds
/// may belong to one case only.
/// </para>
/// <para>
/// A case's tag is its type name, converted by <see cref="System.Text.Json.JsonSerializerOptions.PropertyNamingPolicy"/>,
/// unless <see cref="JsonUnionCaseAttribute"/> names it. A type-parameter case (<c>T</c> in <c>Result&lt;T&gt;</c>) uses the
/// parameter name, so the tag does not change with the type argument.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class JsonUnionTagAttribute : Attribute
{
    /// <summary>The tag property name used when none is given: <c>$type</c>, as in System.Text.Json polymorphism.</summary>
    public const string DefaultPropertyName = "$type";

    /// <summary>Tags the union with a <c>$type</c> property.</summary>
    public JsonUnionTagAttribute()
        : this(DefaultPropertyName)
    {
    }

    /// <summary>Tags the union with a property of the given name.</summary>
    /// <param name="propertyName">The JSON property that holds the tag, written exactly as given.</param>
    public JsonUnionTagAttribute(string propertyName)
    {
        PropertyName = propertyName;
    }

    /// <summary>The JSON property that holds the tag. The naming policy does not change it.</summary>
    public string PropertyName { get; }
}
