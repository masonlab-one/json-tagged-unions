namespace MasonLab.Json.TaggedUnions;

/// <summary>The JSON values a union case can be written as.</summary>
[Flags]
internal enum JsonUnionCaseShape
{
    None = 0,
    Object = 1,
    Array = 2,
    String = 4,
    Number = 8,
    Boolean = 16,

    /// <summary>Unknown until run time (a custom converter, <c>JsonElement</c>, <c>object</c>): any JSON value.</summary>
    Any = 32,
}
