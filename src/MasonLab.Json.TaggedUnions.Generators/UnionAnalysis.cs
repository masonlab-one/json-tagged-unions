using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace MasonLab.Json.TaggedUnions.Generators;

/// <summary>What inspecting a tag converter and its union found: the cases and any problems.</summary>
internal sealed class UnionAnalysis
{
    public UnionAnalysis(
        INamedTypeSymbol converter, INamedTypeSymbol union, string propertyName, IReadOnlyList<UnionCase> cases, IReadOnlyList<PendingDiagnostic> diagnostics)
    {
        Converter = converter;
        Union = union;
        PropertyName = propertyName;
        Cases = cases;
        Diagnostics = diagnostics;
    }

    /// <summary>The user's partial converter class.</summary>
    public INamedTypeSymbol Converter { get; }

    /// <summary>The union as the converter names it, in terms of the converter's own type parameters.</summary>
    public INamedTypeSymbol Union { get; }

    public string PropertyName { get; }

    public IReadOnlyList<UnionCase> Cases { get; }

    public IReadOnlyList<PendingDiagnostic> Diagnostics { get; }

    /// <summary>True when the converter's methods can be generated: no problem was found.</summary>
    public bool CanGenerate => Diagnostics.Count == 0;

    /// <summary>The case written as the given non-object token kind.</summary>
    public UnionCase? CaseFor(CaseShape tokenShape) => Cases.FirstOrDefault(c => (c.Shape & tokenShape) != 0);

    /// <summary>The case that reads JSON values no other case claims: the first case of unknown shape.</summary>
    public UnionCase? Fallback => Cases.FirstOrDefault(c => (c.Shape & CaseShape.Any) != 0);
}
