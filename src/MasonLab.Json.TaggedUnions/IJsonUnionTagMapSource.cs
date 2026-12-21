namespace MasonLab.Json.TaggedUnions;

/// <summary>Gives <see cref="JsonUnionTagMap.FromConverter"/> the map of a generic tag converter without reflection.</summary>
internal interface IJsonUnionTagMapSource
{
    /// <summary>The union's tags, or <see langword="null"/> for a converter that was not generated.</summary>
    JsonUnionTagMap? TagMap { get; }
}
