using MasonLab.Json.TaggedUnions.Generators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace MasonLab.Json.TaggedUnions.Tests;

public sealed class AnalyzerTests
{
    private const string Prelude = """
        using System.Text.Json.Serialization;
        using MasonLab.Json.TaggedUnions;

        public sealed record Cat(string Name, int Lives);
        public sealed record Dog(string Name, bool GoodBoy);

        """;

    [Fact]
    public Task Untagged_union_with_two_object_cases_warns() => Verify(
        "public union {|#0:Pet|}(Cat, Dog);",
        Expect("MLJU100", 0, "Cat", "Dog", "Pet", "object"));

    [Fact]
    public Task Untagged_union_with_two_number_cases_warns() => Verify(
        "public union {|#0:Amount|}(int, long);",
        Expect("MLJU100", 0, "int", "long", "Amount", "number"));

    [Fact]
    public Task Distinct_token_kinds_need_nothing() => Verify("public union Reading(int, string, Cat, bool[]);");

    [Fact]
    public Task A_type_classifier_silences_the_ambiguity_warning() => Verify(
        "[JsonUnion(TypeClassifier = typeof(JsonUnionTypeStructuralClassifier))] public union Pet(Cat, Dog);");

    [Fact]
    public Task A_custom_converter_silences_the_ambiguity_warning() => Verify("""
        [JsonConverter(typeof(PetConverter))] public union Pet(Cat, Dog);
        public sealed class PetConverter : JsonConverter<Pet>
        {
            public override Pet Read(ref System.Text.Json.Utf8JsonReader reader, System.Type typeToConvert, System.Text.Json.JsonSerializerOptions options) => default;
            public override void Write(System.Text.Json.Utf8JsonWriter writer, Pet value, System.Text.Json.JsonSerializerOptions options) { }
        }
        """);

    [Fact]
    public Task Tagged_union_without_converter_warns() => Verify(
        "[JsonUnionTag] public union {|#0:Pet|}(Cat, Dog);",
        Expect("MLJU008", 0, "Pet"));

    [Fact]
    public Task Converter_must_be_partial() => Verify(
        """
        [JsonUnionTag][JsonConverter(typeof(PetConverter))] public union Pet(Cat, Dog);
        public sealed class {|#0:PetConverter|} : JsonTaggedUnionConverter<Pet>
        {
            public override Pet Read(ref System.Text.Json.Utf8JsonReader reader, System.Type typeToConvert, System.Text.Json.JsonSerializerOptions options) => default;
            public override void Write(System.Text.Json.Utf8JsonWriter writer, Pet value, System.Text.Json.JsonSerializerOptions options) { }
        }
        """,
        Expect("MLJU002", 0, "PetConverter", string.Empty));

    [Fact]
    public Task Converter_of_a_non_union_is_an_error() => Verify(
        """
        public sealed class {|#0:CatConverter|} : JsonTaggedUnionConverter<Cat>
        {
            public override Cat Read(ref System.Text.Json.Utf8JsonReader reader, System.Type typeToConvert, System.Text.Json.JsonSerializerOptions options) => null!;
            public override void Write(System.Text.Json.Utf8JsonWriter writer, Cat value, System.Text.Json.JsonSerializerOptions options) { }
        }
        """,
        Expect("MLJU001", 0, "Cat", "CatConverter"));

    [Fact]
    public Task Duplicate_tags_are_an_error() => Verify(
        """
        [JsonUnionTag][JsonConverter(typeof(PetConverter))][JsonUnionCase(typeof(Cat), "pet")][JsonUnionCase(typeof(Dog), "pet")]
        public union Pet(Cat, Dog);
        public sealed partial class {|#0:PetConverter|} : JsonTaggedUnionConverter<Pet>;
        """,
        Expect("MLJU003", 0, "Cat", "Dog", "Pet", "pet"));

    [Fact]
    public Task Two_untagged_cases_of_one_token_kind_are_an_error() => Verify(
        """
        [JsonUnionTag][JsonConverter(typeof(AmountConverter))] public union Amount(int, decimal, Cat);
        public sealed partial class {|#0:AmountConverter|} : JsonTaggedUnionConverter<Amount>;
        """,
        Expect("MLJU004", 0, "int", "decimal", "Amount", "number"));

    [Fact]
    public Task A_polymorphic_case_using_the_tag_property_is_an_error() => Verify(
        """
        [JsonPolymorphic] [JsonDerivedType(typeof(Lion), "lion")] public class Animal { }
        public sealed class Lion : Animal { }
        [JsonUnionTag][JsonConverter(typeof(ZooConverter))] public union Zoo(Animal, Cat);
        public sealed partial class {|#0:ZooConverter|} : JsonTaggedUnionConverter<Zoo>;
        """,
        Expect("MLJU005", 0, "Animal", "Zoo", "$type"));

    [Fact]
    public Task A_nested_tagged_union_with_the_same_tag_property_is_an_error() => Verify(
        """
        [JsonUnionTag("kind")][JsonConverter(typeof(InnerConverter))] public union Inner(Cat, Dog);
        [JsonUnionTag("kind")][JsonConverter(typeof(OuterConverter))] public union Outer(Inner, int);
        public sealed partial class InnerConverter : JsonTaggedUnionConverter<Inner>;
        public sealed partial class {|#0:OuterConverter|} : JsonTaggedUnionConverter<Outer>;
        """,
        Expect("MLJU005", 0, "Inner", "Outer", "kind"));

    [Fact]
    public Task Naming_a_type_that_is_not_a_case_is_an_error() => Verify(
        """
        [JsonUnionTag][JsonConverter(typeof(PetConverter))][{|#0:JsonUnionCase(typeof(string), "text")|}] public union Pet(Cat, Dog);
        public sealed partial class PetConverter : JsonTaggedUnionConverter<Pet>;
        """,
        Expect("MLJU006", 0, "string", "Pet"));

    [Fact]
    public Task Empty_tag_names_are_an_error() => Verify(
        """
        [JsonUnionTag("")][JsonConverter(typeof(PetConverter))] public union Pet(Cat, Dog);
        public sealed partial class {|#0:PetConverter|} : JsonTaggedUnionConverter<Pet>;
        """,
        Expect("MLJU007", 0, "Pet"));

    [Fact]
    public Task Context_missing_a_case_type_warns() => Verify(
        """
        [JsonUnionTag][JsonConverter(typeof(PetConverter))] public union Pet(Cat, Dog);
        public sealed partial class PetConverter : JsonTaggedUnionConverter<Pet>;
        [JsonSerializable(typeof(Pet))][JsonSerializable(typeof(Cat))]
        public sealed partial class {|#0:AppContext|} : JsonSerializerContext;
        """,
        Expect("MLJU009", 0, "AppContext", "Pet", "Dog"));

    [Fact]
    public Task Valid_tagged_union_and_complete_context_report_nothing() => Verify(
        """
        [JsonUnionTag("kind")][JsonUnionCase(typeof(Cat), "cat")][JsonConverter(typeof(PetConverter))]
        public union Pet(Cat, Dog, string);
        public sealed partial class PetConverter : JsonTaggedUnionConverter<Pet>;
        public sealed record Owner(Pet Pet);
        [JsonSerializable(typeof(Owner))][JsonSerializable(typeof(Cat))][JsonSerializable(typeof(Dog))]
        public sealed partial class AppContext : JsonSerializerContext;
        """);

    private static DiagnosticResult Expect(string id, int location, params object[] arguments) =>
        new DiagnosticResult(id, Descriptor(id).DefaultSeverity).WithLocation(location).WithArguments(arguments);

    private static DiagnosticDescriptor Descriptor(string id) =>
        new TaggedUnionAnalyzer().SupportedDiagnostics.Single(d => d.Id == id);

    private static Task Verify(string source, params DiagnosticResult[] expected)
    {
        var test = new CSharpAnalyzerTest<TaggedUnionAnalyzer, DefaultVerifier>
        {
            TestCode = Prelude + source,
            ReferenceAssemblies = new ReferenceAssemblies("net11.0"),
            // Generated converter bodies are not part of this test, and the compiler's own errors about them are not either.
            CompilerDiagnostics = CompilerDiagnostics.None,
        };
        test.TestState.AdditionalReferences.AddRange(TestCompilation.References);
        test.SolutionTransforms.Add((solution, projectId) =>
        {
            var project = solution.GetProject(projectId)!;
            return solution.WithProjectParseOptions(projectId, ((CSharpParseOptions)project.ParseOptions!).WithLanguageVersion(LanguageVersion.Preview));
        });
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync(TestContext.Current.CancellationToken);
    }
}
