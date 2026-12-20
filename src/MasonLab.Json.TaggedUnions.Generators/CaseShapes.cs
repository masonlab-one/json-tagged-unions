using System.Linq;
using Microsoft.CodeAnalysis;

namespace MasonLab.Json.TaggedUnions.Generators;

/// <summary>Works out from a case type's symbol which JSON values System.Text.Json writes it as by default.</summary>
internal static class CaseShapes
{
    private const int MaxUnionDepth = 8;

    public static CaseShape Of(ITypeSymbol type) => Of(type, 0);

    /// <summary>The non-object JSON token kinds of a shape, one flag each.</summary>
    public static readonly CaseShape[] TokenShapes = [CaseShape.Array, CaseShape.String, CaseShape.Number, CaseShape.Boolean];

    public static string Describe(CaseShape shape) => shape switch
    {
        CaseShape.Array => "array",
        CaseShape.String => "string",
        CaseShape.Number => "number",
        CaseShape.Boolean => "Boolean",
        _ => "object",
    };

    private static CaseShape Of(ITypeSymbol type, int depth)
    {
        if (type is ITypeParameterSymbol)
        {
            return CaseShape.Any;
        }

        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
        {
            return Of(nullable.TypeArguments[0], depth);
        }

        switch (type.SpecialType)
        {
            case SpecialType.System_String:
            case SpecialType.System_Char:
            case SpecialType.System_DateTime:
                return CaseShape.String;
            case SpecialType.System_Boolean:
                return CaseShape.Boolean;
            case SpecialType.System_SByte:
            case SpecialType.System_Byte:
            case SpecialType.System_Int16:
            case SpecialType.System_UInt16:
            case SpecialType.System_Int32:
            case SpecialType.System_UInt32:
            case SpecialType.System_Int64:
            case SpecialType.System_UInt64:
            case SpecialType.System_Single:
            case SpecialType.System_Double:
            case SpecialType.System_Decimal:
                return CaseShape.Number;
            case SpecialType.System_Object:
                return CaseShape.Any;
        }

        if (type.TypeKind == TypeKind.Enum)
        {
            return CaseShape.Number | CaseShape.String;
        }

        if (type is IArrayTypeSymbol array)
        {
            return array.ElementType.SpecialType == SpecialType.System_Byte ? CaseShape.String : CaseShape.Array;
        }

        switch (type.ToDisplayString())
        {
            case "System.Guid":
            case "System.DateTimeOffset":
            case "System.DateOnly":
            case "System.TimeOnly":
            case "System.TimeSpan":
            case "System.Uri":
            case "System.Version":
                return CaseShape.String;
            case "System.Half":
            case "System.Int128":
            case "System.UInt128":
                return CaseShape.Number;
            case "System.Text.Json.JsonElement":
            case "System.Text.Json.JsonDocument":
            case "System.Text.Json.Nodes.JsonNode":
                return CaseShape.Any;
        }

        if (type.IsUnion)
        {
            return depth >= MaxUnionDepth
                ? CaseShape.Any
                : type.UnionCaseTypes.Aggregate(CaseShape.None, (shape, caseType) => shape | Of(caseType, depth + 1));
        }

        if (Symbols.HasAttribute(type, Symbols.JsonConverterAttribute))
        {
            return CaseShape.Any;
        }

        if (Symbols.IsDictionary(type))
        {
            return CaseShape.Object;
        }

        return Symbols.IsEnumerable(type) ? CaseShape.Array : CaseShape.Object;
    }
}
