using Microsoft.CodeAnalysis;

namespace MasonLab.Json.TaggedUnions.Generators;

/// <summary>The diagnostics the analyzer reports.</summary>
internal static class TaggedUnionDiagnostics
{
    private const string Category = "MasonLab.Json.TaggedUnions";
    private const string HelpLink = "https://docs.masonlab.one/packages/json-tagged-unions/troubleshooting/";

    public static readonly DiagnosticDescriptor NotAUnion = new(
        "MLJU001",
        "A tag converter needs a union type",
        "'{0}' is not a union type, so '{1}' cannot convert it",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor NotPartial = new(
        "MLJU002",
        "A tag converter must be partial",
        "Converter '{0}'{1} is not partial, so its Read and Write methods cannot be generated",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor DuplicateTag = new(
        "MLJU003",
        "Two cases use the same tag",
        "Cases '{0}' and '{1}' of union '{2}' both use the tag '{3}'; name one with [JsonUnionCase]",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor SameTokenKind = new(
        "MLJU004",
        "Two untagged cases are written as the same kind of JSON value",
        "Cases '{0}' and '{1}' of union '{2}' are both written as a JSON {3}, which carries no tag, so a reader cannot tell them apart",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor TagPropertyClash = new(
        "MLJU005",
        "A case already uses the tag property",
        "Case '{0}' of union '{1}' writes its own '{2}' property; choose another name in [JsonUnionTag(\"...\")]",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor NotACase = new(
        "MLJU006",
        "[JsonUnionCase] names a type that is not a case",
        "'{0}' is not a case of union '{1}'",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor EmptyName = new(
        "MLJU007",
        "A tag name is empty",
        "The tag property name and every [JsonUnionCase] tag of union '{0}' must be non-empty",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);



    public static readonly DiagnosticDescriptor NoConverter = new(
        "MLJU008",
        "A tagged union has no tag converter",
        "Union '{0}' has [JsonUnionTag] but no tag converter or classifier, so the tag is neither written nor read; declare 'public sealed partial class {0}JsonConverter : JsonTaggedUnionConverter<{0}>;' and add [JsonConverter(typeof({0}JsonConverter))] to the union",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor CaseNotInContext = new(
        "MLJU009",
        "A source-generated context lacks a union case type",
        "Context '{0}' reaches tagged union '{1}' but has no metadata for its case type '{2}'; add [JsonSerializable(typeof({2}))]",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor Ambiguous = new(
        "MLJU100",
        "System.Text.Json cannot tell these union cases apart",
        "Cases '{0}' and '{1}' of union '{2}' are both read from a JSON {3}, so deserializing '{2}' fails; add [JsonUnionTag] and a tag converter, or set a type classifier",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLink);
}
