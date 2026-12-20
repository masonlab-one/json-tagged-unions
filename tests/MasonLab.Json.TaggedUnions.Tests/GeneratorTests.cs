using MasonLab.Json.TaggedUnions.Generators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace MasonLab.Json.TaggedUnions.Tests;

public sealed class GeneratorTests
{
    private const string Prelude = """
        using System.Text.Json.Serialization;
        using MasonLab.Json.TaggedUnions;
        namespace Shop;
        public sealed record Cat(string Name, int Lives);
        public sealed record Dog(string Name, bool GoodBoy);

        """;

    [Fact]
    public void Generated_converter_compiles_without_warnings()
    {
        var (output, generated) = Run("""
            [JsonUnionTag("kind")][JsonConverter(typeof(PetConverter))] public union Pet(Cat, Dog, string, int?);
            public sealed partial class PetConverter : JsonTaggedUnionConverter<Pet>;
            [JsonUnionTag][JsonConverter(typeof(ResultConverter<>))] public union Result<T>(T, Dog);
            public sealed partial class ResultConverter<TValue> : JsonTaggedUnionConverter<Result<TValue>>;
            public static partial class Outer { public sealed partial class Inner : JsonTaggedUnionConverter<Pet>; }
            """);

        Assert.Equal(3, generated.Length);
        Assert.Empty(output.GetDiagnostics(TestContext.Current.CancellationToken).Where(d => d.Severity >= DiagnosticSeverity.Warning));
        var pet = generated.Single(t => t.FilePath.EndsWith("Shop.PetConverter.g.cs", StringComparison.Ordinal)).ToString();
        Assert.Contains("new string?[] { \"Cat\", \"Dog\", null, null }", pet, StringComparison.Ordinal);
        Assert.Contains("case global::System.Text.Json.JsonTokenType.String:", pet, StringComparison.Ordinal);
    }

    [Fact]
    public void Type_parameter_case_is_tagged_with_the_unions_parameter_name()
    {
        var (_, generated) = Run("""
            [JsonUnionTag] public union Result<T>(T, Dog);
            public sealed partial class ResultConverter<TValue> : JsonTaggedUnionConverter<Result<TValue>>;
            """);
        var source = Assert.Single(generated).ToString();
        Assert.Contains("new string?[] { \"T\", \"Dog\" }", source, StringComparison.Ordinal);
        Assert.Contains("case TValue case0:", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Converters_with_problems_get_no_code()
    {
        var (_, generated) = Run("""
            [JsonUnionTag] public union Amount(int, long);
            public sealed partial class AmountConverter : JsonTaggedUnionConverter<Amount>;
            """);
        Assert.Empty(generated);
    }

    [Fact]
    public void Other_classes_are_ignored()
    {
        var (_, generated) = Run("public sealed class Plain : System.Exception;");
        Assert.Empty(generated);
    }

    private static (Compilation Output, SyntaxTree[] Generated) Run(string source)
    {
        var input = TestCompilation.Create(Prelude + source);
        var driver = CSharpGeneratorDriver.Create(
            [new TaggedUnionGenerator().AsSourceGenerator()],
            parseOptions: (CSharpParseOptions)input.SyntaxTrees[0].Options);
        driver.RunGeneratorsAndUpdateCompilation(input, out var output, out _, TestContext.Current.CancellationToken);
        return (output, output.SyntaxTrees.Skip(1).ToArray());
    }
}
