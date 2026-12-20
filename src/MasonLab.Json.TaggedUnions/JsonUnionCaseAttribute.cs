namespace MasonLab.Json.TaggedUnions;

/// <summary>
/// Names the tag of one case of a union that carries <see cref="JsonUnionTagAttribute"/>. The name is written exactly as
/// given; the naming policy does not change it.
/// </summary>
/// <remarks>
/// The attribute goes on the union, not on the case type, so cases can be types from other assemblies.
/// </remarks>
[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class JsonUnionCaseAttribute : Attribute
{
    /// <summary>Names the tag of a case.</summary>
    /// <param name="caseType">One of the union's case types.</param>
    /// <param name="tag">The tag value written for that case.</param>
    public JsonUnionCaseAttribute(Type caseType, string tag)
    {
        CaseType = caseType;
        Tag = tag;
    }

    /// <summary>The case type.</summary>
    public Type CaseType { get; }

    /// <summary>The tag value written for <see cref="CaseType"/>.</summary>
    public string Tag { get; }
}
