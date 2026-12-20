using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace MasonLab.Json.TaggedUnions.Generators;

/// <summary>
/// Finds the case types of tagged unions that a <c>JsonSerializerContext</c> reaches but has no metadata for.
/// </summary>
/// <remarks>
/// System.Text.Json's source generator stops at a type with a custom converter, so it never generates metadata for a
/// tagged union's cases. The tag converter asks the options for them at run time, which fails unless each case type is
/// also listed with <c>[JsonSerializable]</c> or reached from a listed type. This walk approximates the generator's: it
/// follows public properties and fields, element types and type arguments.
/// </remarks>
internal static class ContextInspector
{
    public const string JsonSerializerContext = "System.Text.Json.Serialization.JsonSerializerContext";
    public const string JsonSerializableAttribute = "System.Text.Json.Serialization.JsonSerializableAttribute";
    private const int MaxDepth = 16;

    public static bool IsContext(INamedTypeSymbol type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.ToDisplayString() == JsonSerializerContext)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Pairs of (tagged union, case type) for case types the context has no metadata for.</summary>
    public static IEnumerable<(ITypeSymbol Union, ITypeSymbol CaseType)> MissingCaseTypes(INamedTypeSymbol context)
    {
        var roots = context.GetAttributes()
            .Where(a => a.AttributeClass?.ToDisplayString() == JsonSerializableAttribute && a.ConstructorArguments.Length > 0)
            .Select(a => a.ConstructorArguments[0].Value)
            .OfType<ITypeSymbol>()
            .ToList();

        var covered = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        var needed = new List<(ITypeSymbol Union, ITypeSymbol CaseType)>();
        foreach (var root in roots)
        {
            Walk(root, covered, needed, 0);
        }

        // A case type reached only through another tagged union is still needed, so walk the needed ones too.
        for (var i = 0; i < needed.Count; i++)
        {
            Walk(needed[i].CaseType, new HashSet<ITypeSymbol>(covered, SymbolEqualityComparer.Default), needed, 0, coverRoot: false);
        }

        return needed
            .Where(n => !covered.Contains(Strip(n.CaseType)))
            .GroupBy(n => Strip(n.CaseType), SymbolEqualityComparer.Default)
            .Select(g => g.First());
    }

    private static void Walk(
        ITypeSymbol type, HashSet<ITypeSymbol> covered, List<(ITypeSymbol, ITypeSymbol)> needed, int depth, bool coverRoot = true)
    {
        type = Strip(type);
        if (depth > MaxDepth || type is ITypeParameterSymbol || type.TypeKind == TypeKind.Error)
        {
            return;
        }

        if (coverRoot && !covered.Add(type))
        {
            return;
        }

        if (type is IArrayTypeSymbol array)
        {
            Walk(array.ElementType, covered, needed, depth + 1);
            return;
        }

        if (type is not INamedTypeSymbol named)
        {
            return;
        }

        if (named.IsUnion && Symbols.HasTagConverter(named))
        {
            foreach (var caseType in named.UnionCaseTypes)
            {
                needed.Add((named, caseType));
            }

            return;
        }

        if (Symbols.HasAttribute(named, Symbols.JsonConverterAttribute) || named.SpecialType != SpecialType.None || named.TypeKind == TypeKind.Enum)
        {
            return;
        }

        foreach (var argument in named.TypeArguments)
        {
            Walk(argument, covered, needed, depth + 1);
        }

        if (named.IsUnion)
        {
            foreach (var caseType in named.UnionCaseTypes)
            {
                Walk(caseType, covered, needed, depth + 1);
            }

            return;
        }

        if (named.ContainingNamespace?.ToDisplayString().StartsWith("System", System.StringComparison.Ordinal) == true)
        {
            return;
        }

        foreach (var member in named.GetMembers())
        {
            var memberType = member switch
            {
                IPropertySymbol { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public } property => property.Type,
                IFieldSymbol { IsStatic: false, DeclaredAccessibility: Accessibility.Public, IsImplicitlyDeclared: false } field => field.Type,
                _ => null,
            };
            if (memberType is not null)
            {
                Walk(memberType, covered, needed, depth + 1);
            }
        }
    }

    private static ITypeSymbol Strip(ITypeSymbol type) => type.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
}
