using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace MasonLab.Json.TaggedUnions.Generators;

/// <summary>
/// Reports problems with tag converters, tagged unions without a converter, and untagged unions whose cases
/// System.Text.Json's default classifier cannot tell apart.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TaggedUnionAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [
        TaggedUnionDiagnostics.NotAUnion,
        TaggedUnionDiagnostics.NotPartial,
        TaggedUnionDiagnostics.DuplicateTag,
        TaggedUnionDiagnostics.SameTokenKind,
        TaggedUnionDiagnostics.TagPropertyClash,
        TaggedUnionDiagnostics.NotACase,
        TaggedUnionDiagnostics.EmptyName,
        TaggedUnionDiagnostics.NoConverter,
        TaggedUnionDiagnostics.CaseNotInContext,
        TaggedUnionDiagnostics.Ambiguous,
    ];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
    }

    private static void AnalyzeType(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (type.TypeKind == TypeKind.Class && ContextInspector.IsContext(type))
        {
            foreach (var (taggedUnion, caseType) in ContextInspector.MissingCaseTypes(type))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    TaggedUnionDiagnostics.CaseNotInContext, type.Locations.FirstOrDefault(), type.Name, taggedUnion.ToDisplayString(), caseType.ToDisplayString()));
            }

            return;
        }

        if (type.TypeKind == TypeKind.Class && Symbols.TaggedUnionOf(type) is { } union)
        {
            if (type.IsAbstract)
            {
                return;
            }

            foreach (var diagnostic in UnionInspector.Inspect(type, union, context.CancellationToken).Diagnostics)
            {
                context.ReportDiagnostic(diagnostic.ToDiagnostic());
            }

            return;
        }

        if (UnionInspector.InspectUnion(type) is { } found)
        {
            context.ReportDiagnostic(found.ToDiagnostic());
        }
    }
}
