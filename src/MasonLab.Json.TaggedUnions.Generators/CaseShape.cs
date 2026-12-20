using System;

namespace MasonLab.Json.TaggedUnions.Generators;

/// <summary>The JSON values a union case can be written as.</summary>
[Flags]
internal enum CaseShape
{
    None = 0,
    Object = 1,
    Array = 2,
    String = 4,
    Number = 8,
    Boolean = 16,

    /// <summary>Unknown until run time: a type parameter, <c>object</c>, <c>JsonElement</c> or a custom converter.</summary>
    Any = 32,
}
