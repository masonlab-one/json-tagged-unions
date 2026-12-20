using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MasonLab.Json.TaggedUnions.Generators;

/// <summary>
/// Writes the <c>Read</c> and <c>Write</c> methods of every partial class that derives from
/// <c>JsonTaggedUnionConverter&lt;TUnion&gt;</c>. Converters with problems get no methods; <see cref="TaggedUnionAnalyzer"/>
/// reports why.
/// </summary>
/// <remarks>
/// The user declares the converter class, so System.Text.Json's own source generator, which cannot see other
/// generators' output, still finds a converter type in <c>[JsonConverter]</c> and instantiates it.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class TaggedUnionGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // The transform returns plain strings, so unchanged converters are cached between edits.
        var sources = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax { BaseList: not null },
                static (syntaxContext, cancellationToken) =>
                {
                    if (syntaxContext.SemanticModel.GetDeclaredSymbol(syntaxContext.Node, cancellationToken) is not INamedTypeSymbol converter
                        || Symbols.TaggedUnionOf(converter) is not { } union
                        || converter.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(cancellationToken) != syntaxContext.Node)
                    {
                        return default;
                    }

                    var analysis = UnionInspector.Inspect(converter, union, cancellationToken);
                    return analysis.CanGenerate ? (ConverterSource.HintName(converter), ConverterSource.Write(analysis)) : default;
                })
            .Where(static generated => generated.Item1 is not null);

        context.RegisterSourceOutput(sources, static (output, generated) => output.AddSource(generated.Item1!, generated.Item2!));
    }
}
