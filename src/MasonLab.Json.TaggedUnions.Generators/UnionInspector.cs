using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MasonLab.Json.TaggedUnions.Generators;

/// <summary>Reads a tag converter, its union and their attributes; shared by the generator and the analyzer.</summary>
internal static class UnionInspector
{
    /// <summary>Inspects a class deriving from <c>JsonTaggedUnionConverter&lt;TUnion&gt;</c>.</summary>
    public static UnionAnalysis Inspect(INamedTypeSymbol converter, INamedTypeSymbol union, CancellationToken cancellationToken)
    {
        var diagnostics = new List<PendingDiagnostic>();
        var location = converter.Locations.FirstOrDefault();
        var definition = union.OriginalDefinition;
        var tagAttribute = Symbols.FindAttribute(converter, Symbols.JsonUnionTagAttribute) ?? Symbols.FindAttribute(definition, Symbols.JsonUnionTagAttribute);
        var propertyName = PropertyNameOf(tagAttribute);

        if (!union.IsUnion)
        {
            diagnostics.Add(new PendingDiagnostic(TaggedUnionDiagnostics.NotAUnion, location, union.ToDisplayString(), converter.Name));
            return new UnionAnalysis(converter, union, propertyName, [], diagnostics);
        }

        CheckPartial(converter, location, diagnostics, cancellationToken);

        // Tags named on the converter win over tags named on the union. Names are matched against the union's own
        // declaration, so a type-parameter case keeps its parameter name (T) whatever the converter calls it.
        var named = new Dictionary<ITypeSymbol, string>(SymbolEqualityComparer.Default);
        var emptyName = propertyName.Length == 0;
        foreach (var owner in new ISymbol[] { definition, converter })
        {
            foreach (var attribute in owner.GetAttributes().Where(a => a.AttributeClass?.ToDisplayString() == Symbols.JsonUnionCaseAttribute))
            {
                if (attribute.ConstructorArguments.Length != 2 || attribute.ConstructorArguments[0].Value is not ITypeSymbol caseType)
                {
                    continue;
                }

                var tag = attribute.ConstructorArguments[1].Value as string ?? string.Empty;
                emptyName |= tag.Length == 0;
                if (!definition.UnionCaseTypes.Any(c => Same(c, caseType)) && !union.UnionCaseTypes.Any(c => Same(c, caseType)))
                {
                    var attributeLocation = attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation() ?? location;
                    diagnostics.Add(new PendingDiagnostic(TaggedUnionDiagnostics.NotACase, attributeLocation, caseType.ToDisplayString(), definition.Name));
                    continue;
                }

                named[Strip(caseType)] = tag;
            }
        }

        if (emptyName)
        {
            diagnostics.Add(new PendingDiagnostic(TaggedUnionDiagnostics.EmptyName, location, definition.Name));
        }

        var cases = new List<UnionCase>();
        for (var i = 0; i < union.UnionCaseTypes.Length; i++)
        {
            var caseType = union.UnionCaseTypes[i];
            var declaredType = i < definition.UnionCaseTypes.Length ? definition.UnionCaseTypes[i] : caseType;
            var shape = CaseShapes.Of(caseType);
            string? tag = null;
            var followsPolicy = false;
            if ((shape & (CaseShape.Object | CaseShape.Any)) != 0)
            {
                followsPolicy = !named.TryGetValue(Strip(declaredType), out tag) && !named.TryGetValue(Strip(caseType), out tag);
                tag ??= declaredType.Name;
            }

            cases.Add(new UnionCase(i, caseType, shape, tag, followsPolicy));
            if (ClashesWithTag(caseType, propertyName))
            {
                diagnostics.Add(new PendingDiagnostic(TaggedUnionDiagnostics.TagPropertyClash, location, caseType.ToDisplayString(), definition.Name, propertyName));
            }
        }

        CheckTags(definition, cases, location, diagnostics);
        CheckTokenKinds(definition, cases, location, diagnostics, TaggedUnionDiagnostics.SameTokenKind, includeObjects: false);
        return new UnionAnalysis(converter, union, propertyName, cases, diagnostics);
    }

    /// <summary>
    /// For a union declaration: MLJU008 when it has <c>[JsonUnionTag]</c> but no tag converter or classifier, or MLJU100
    /// when it has no tag, converter or classifier and System.Text.Json's default classifier cannot tell two cases apart.
    /// </summary>
    public static PendingDiagnostic? InspectUnion(INamedTypeSymbol union)
    {
        if (!union.IsUnion || Symbols.HasTagConverter(union) || HasClassifier(union))
        {
            return null;
        }

        var location = union.Locations.FirstOrDefault();
        if (Symbols.HasAttribute(union, Symbols.JsonUnionTagAttribute))
        {
            return new PendingDiagnostic(TaggedUnionDiagnostics.NoConverter, location, union.Name);
        }

        if (Symbols.HasAttribute(union, Symbols.JsonConverterAttribute))
        {
            return null;
        }

        var cases = union.UnionCaseTypes.Select((t, i) => new UnionCase(i, t, CaseShapes.Of(t), null, false)).ToList();
        var found = new List<PendingDiagnostic>();
        CheckTokenKinds(union, cases, location, found, TaggedUnionDiagnostics.Ambiguous, includeObjects: true);
        return found.FirstOrDefault();
    }

    private static bool HasClassifier(INamedTypeSymbol union) =>
        Symbols.FindAttribute(union, Symbols.JsonUnionAttribute) is { } unionAttribute
        && unionAttribute.NamedArguments.Any(a => a.Key == "TypeClassifier" && a.Value.Value is not null);

    private static string PropertyNameOf(AttributeData? tagAttribute) =>
        tagAttribute is { ConstructorArguments.Length: 1 }
            ? tagAttribute.ConstructorArguments[0].Value as string ?? string.Empty
            : Symbols.DefaultTagPropertyName;

    private static void CheckPartial(INamedTypeSymbol converter, Location? location, List<PendingDiagnostic> diagnostics, CancellationToken cancellationToken)
    {
        if (!IsPartial(converter, cancellationToken))
        {
            diagnostics.Add(new PendingDiagnostic(TaggedUnionDiagnostics.NotPartial, location, converter.Name, string.Empty));
            return;
        }

        for (var outer = converter.ContainingType; outer is not null; outer = outer.ContainingType)
        {
            if (!IsPartial(outer, cancellationToken))
            {
                diagnostics.Add(new PendingDiagnostic(TaggedUnionDiagnostics.NotPartial, location, converter.Name, $" or its containing type '{outer.Name}'"));
                return;
            }
        }
    }

    private static void CheckTags(INamedTypeSymbol union, List<UnionCase> cases, Location? location, List<PendingDiagnostic> diagnostics)
    {
        var tagged = cases.Where(c => c.Tag is not null).ToList();
        for (var i = 0; i < tagged.Count; i++)
        {
            for (var j = i + 1; j < tagged.Count; j++)
            {
                if (string.Equals(tagged[i].Tag, tagged[j].Tag, StringComparison.Ordinal))
                {
                    diagnostics.Add(new PendingDiagnostic(
                        TaggedUnionDiagnostics.DuplicateTag, location, tagged[i].Type.ToDisplayString(), tagged[j].Type.ToDisplayString(), union.Name, tagged[i].Tag));
                    return;
                }
            }
        }
    }

    private static void CheckTokenKinds(
        INamedTypeSymbol union, List<UnionCase> cases, Location? location, List<PendingDiagnostic> diagnostics, DiagnosticDescriptor descriptor, bool includeObjects)
    {
        var kinds = includeObjects ? new[] { CaseShape.Object }.Concat(CaseShapes.TokenShapes) : CaseShapes.TokenShapes;
        foreach (var kind in kinds)
        {
            var sharing = cases.Where(c => (c.Shape & kind) != 0).Take(2).ToList();
            if (sharing.Count == 2)
            {
                diagnostics.Add(new PendingDiagnostic(
                    descriptor, location, sharing[0].Type.ToDisplayString(), sharing[1].Type.ToDisplayString(), union.Name, CaseShapes.Describe(kind)));
                return;
            }
        }
    }

    // A case that is a [JsonPolymorphic] type, or a tagged union, writing its own tag under the same property name.
    private static bool ClashesWithTag(ITypeSymbol caseType, string propertyName)
    {
        if (string.Equals(Symbols.PolymorphicPropertyName(caseType), propertyName, StringComparison.Ordinal))
        {
            return true;
        }

        if (!caseType.IsUnion || Symbols.FindAttribute(caseType.OriginalDefinition, Symbols.JsonUnionTagAttribute) is not { } innerTag)
        {
            return false;
        }

        return string.Equals(PropertyNameOf(innerTag), propertyName, StringComparison.Ordinal);
    }

    private static bool IsPartial(INamedTypeSymbol type, CancellationToken cancellationToken) =>
        type.DeclaringSyntaxReferences.Any(r =>
            r.GetSyntax(cancellationToken) is TypeDeclarationSyntax declaration
            && declaration.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword)));

    private static bool Same(ITypeSymbol left, ITypeSymbol right) => SymbolEqualityComparer.Default.Equals(Strip(left), Strip(right));

    private static ITypeSymbol Strip(ITypeSymbol type) => type.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
}
