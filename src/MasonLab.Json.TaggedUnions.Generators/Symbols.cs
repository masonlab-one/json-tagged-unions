using System.Linq;
using Microsoft.CodeAnalysis;

namespace MasonLab.Json.TaggedUnions.Generators;

/// <summary>Names of the attributes and interfaces the generator looks for, and small symbol checks.</summary>
internal static class Symbols
{
    public const string JsonUnionTagAttribute = "MasonLab.Json.TaggedUnions.JsonUnionTagAttribute";
    public const string JsonUnionCaseAttribute = "MasonLab.Json.TaggedUnions.JsonUnionCaseAttribute";
    public const string JsonConverterAttribute = "System.Text.Json.Serialization.JsonConverterAttribute";
    public const string JsonUnionAttribute = "System.Text.Json.Serialization.JsonUnionAttribute";
    public const string JsonTaggedUnionConverter = "MasonLab.Json.TaggedUnions.JsonTaggedUnionConverter<TUnion>";
    public const string JsonPolymorphicAttribute = "System.Text.Json.Serialization.JsonPolymorphicAttribute";
    public const string DefaultTagPropertyName = "$type";

    public static AttributeData? FindAttribute(ISymbol symbol, string metadataName) =>
        symbol.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == metadataName);

    public static bool HasAttribute(ISymbol symbol, string metadataName) => FindAttribute(symbol, metadataName) is not null;

    /// <summary>True when the type is, or derives from, <c>JsonTaggedUnionConverter&lt;TUnion&gt;</c>; gives the union.</summary>
    public static INamedTypeSymbol? TaggedUnionOf(INamedTypeSymbol converter)
    {
        for (var current = converter.BaseType; current is not null; current = current.BaseType)
        {
            if (current.OriginalDefinition.ToDisplayString() == JsonTaggedUnionConverter && current.TypeArguments[0] is INamedTypeSymbol union)
            {
                return union;
            }
        }

        return null;
    }

    /// <summary>True when the type has <c>[JsonConverter]</c> naming a tag converter.</summary>
    public static bool HasTagConverter(INamedTypeSymbol type) =>
        type.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == JsonConverterAttribute
            && a.ConstructorArguments.Length == 1
            && a.ConstructorArguments[0].Value is INamedTypeSymbol converter
            && TaggedUnionOf(converter.OriginalDefinition) is not null);

    public static bool IsDictionary(ITypeSymbol type) => Implements(type, "System.Collections.Generic.IDictionary<TKey, TValue>")
        || Implements(type, "System.Collections.Generic.IReadOnlyDictionary<TKey, TValue>")
        || Implements(type, "System.Collections.IDictionary");

    public static bool IsEnumerable(ITypeSymbol type) => Implements(type, "System.Collections.IEnumerable");

    /// <summary>The discriminator property of a <c>[JsonPolymorphic]</c> type, or null when the type is not one.</summary>
    public static string? PolymorphicPropertyName(ITypeSymbol type)
    {
        var attribute = FindAttribute(type, JsonPolymorphicAttribute);
        if (attribute is null)
        {
            return null;
        }

        var named = attribute.NamedArguments.FirstOrDefault(a => a.Key == "TypeDiscriminatorPropertyName");
        return named.Value.Value as string ?? DefaultTagPropertyName;
    }

    private static bool Implements(ITypeSymbol type, string definition) =>
        type.ToDisplayString() == definition
        || type.OriginalDefinition.ToDisplayString() == definition
        || type.AllInterfaces.Any(i => i.OriginalDefinition.ToDisplayString() == definition);
}
