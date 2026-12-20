using Microsoft.CodeAnalysis;

namespace MasonLab.Json.TaggedUnions.Generators;

/// <summary>One case of a tagged union as the generator sees it.</summary>
internal sealed class UnionCase
{
    public UnionCase(int index, ITypeSymbol type, CaseShape shape, string? tag, bool tagFollowsNamingPolicy)
    {
        Index = index;
        Type = type;
        Shape = shape;
        Tag = tag;
        TagFollowsNamingPolicy = tagFollowsNamingPolicy;
    }

    /// <summary>Position in the union declaration, as System.Text.Json numbers the cases.</summary>
    public int Index { get; }

    public ITypeSymbol Type { get; }

    public CaseShape Shape { get; }

    /// <summary>The tag, or null when the case is never written as an object.</summary>
    public string? Tag { get; }

    public bool TagFollowsNamingPolicy { get; }

    /// <summary>True when the case may be written as an object, so it carries a tag.</summary>
    public bool IsTagged => (Shape & (CaseShape.Object | CaseShape.Any)) != 0;
}
