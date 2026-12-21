using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace MasonLab.Json.TaggedUnions.OpenApi.Tests;

public sealed class SchemaShapeTests
{
    [Fact]
    public async Task An_all_object_union_is_oneOf_its_case_components_with_a_discriminator()
    {
        var document = await OpenApiDocuments.GenerateAsync();
        var pet = document.Schema("Pet");

        Assert.Equal("object", pet["type"]!.GetValue<string>());
        Assert.Null(pet["anyOf"]);
        Assert.Equal(["#/components/schemas/PetCat", "#/components/schemas/PetDog"], Refs(pet["oneOf"]));
        Assert.Equal("kind", pet["discriminator"]!["propertyName"]!.GetValue<string>());
        Assert.Equal(
            new Dictionary<string, string> { ["cat"] = "#/components/schemas/PetCat", ["dog"] = "#/components/schemas/PetDog" },
            pet["discriminator"]!["mapping"]!.AsObject().ToDictionary(p => p.Key, p => p.Value!.GetValue<string>()));
    }

    [Fact]
    public async Task A_case_component_puts_the_tag_first_as_a_required_constant_and_refers_to_the_case_type()
    {
        var document = await OpenApiDocuments.GenerateAsync();
        var petCat = document.Schema("PetCat");

        var allOf = petCat["allOf"]!.AsArray();
        Assert.Equal(2, allOf.Count);
        AssertTag(allOf[0]!, "kind", "cat");
        Assert.Equal("#/components/schemas/Cat", allOf[1]!["$ref"]!.GetValue<string>());
    }

    [Fact]
    public async Task The_case_type_component_is_left_without_a_tag()
    {
        var document = await OpenApiDocuments.GenerateAsync();
        var cat = document.Schema("Cat");

        Assert.Equal(["name", "lives"], cat["properties"]!.AsObject().Select(p => p.Key));
        Assert.Equal(["name", "lives"], cat["required"]!.AsArray().Select(n => n!.GetValue<string>()));
    }

    [Fact]
    public async Task A_case_type_shared_by_two_unions_gets_one_case_component_per_union()
    {
        var document = await OpenApiDocuments.GenerateAsync();

        AssertTag(document.Schema("PetCat")["allOf"]![0]!, "kind", "cat");
        AssertTag(document.Schema("AnimalCat")["allOf"]![0]!, "$type", "cat");
        AssertTag(document.Schema("InnerCat")["allOf"]![0]!, "type", "cat");
        Assert.Equal("#/components/schemas/Cat", document.Schema("AnimalCat")["allOf"]![1]!["$ref"]!.GetValue<string>());
        Assert.Equal("$type", document.Schema("Animal")["discriminator"]!["propertyName"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_union_with_primitive_cases_is_oneOf_without_a_discriminator()
    {
        var document = await OpenApiDocuments.GenerateAsync();
        var reading = document.Schema("Reading");

        Assert.Null(reading["discriminator"]);
        Assert.Null(reading["type"]);
        var oneOf = reading["oneOf"]!.AsArray();
        Assert.Equal(4, oneOf.Count);
        Assert.Equal("integer", oneOf[0]!["type"]!.GetValue<string>());
        Assert.Null(oneOf[0]!["pattern"]);
        Assert.Equal("string", oneOf[1]!["type"]!.GetValue<string>());
        Assert.Equal("#/components/schemas/ReadingSensor", oneOf[2]!["$ref"]!.GetValue<string>());
        Assert.Equal("array", oneOf[3]!["type"]!.GetValue<string>());
        AssertTag(document.Schema("ReadingSensor")["allOf"]![0]!, "$type", "sensor");
    }

    [Fact]
    public async Task Default_tags_follow_the_naming_policy_and_named_tags_do_not()
    {
        var camel = await OpenApiDocuments.GenerateAsync();
        var snake = await OpenApiDocuments.GenerateAsync(json: options => options.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower);
        var none = await OpenApiDocuments.GenerateAsync(json: options => options.PropertyNamingPolicy = null);

        Assert.Equal(["guideDog", "cat"], MappingKeys(camel.Schema("Service")));
        Assert.Equal(["guide_dog", "cat"], MappingKeys(snake.Schema("Service")));
        Assert.Equal(["GuideDog", "Cat"], MappingKeys(none.Schema("Service")));
        Assert.Equal(["cat", "Dog"], MappingKeys(none.Schema("Pet")));
        AssertTag(snake.Schema("ServiceGuideDog")["allOf"]![0]!, "kind", "guide_dog");
    }

    [Fact]
    public async Task A_nested_tagged_union_keeps_its_own_discriminator_inside_the_outer_case()
    {
        var document = await OpenApiDocuments.GenerateAsync();

        var nest = document.Schema("Nest");
        Assert.Equal(["inner", "sensor"], MappingKeys(nest));
        var nestInner = document.Schema("NestInner")["allOf"]!.AsArray();
        AssertTag(nestInner[0]!, "kind", "inner");
        Assert.Equal("#/components/schemas/Inner", nestInner[1]!["$ref"]!.GetValue<string>());
        Assert.Equal("type", document.Schema("Inner")["discriminator"]!["propertyName"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_nested_untagged_union_case_makes_the_outer_union_mixed()
    {
        var document = await OpenApiDocuments.GenerateAsync();
        var outer = document.Schema("Outer");

        Assert.Null(outer["discriminator"]);
        Assert.Equal(
            ["#/components/schemas/OuterInner", "#/components/schemas/OuterSensor", "#/components/schemas/Scalar"],
            Refs(outer["oneOf"]));
    }

    [Fact]
    public async Task A_generic_union_tags_the_type_parameter_case_and_follows_the_type_argument()
    {
        var document = await OpenApiDocuments.GenerateAsync();

        var ofOrder = document.Schema("ResultOfOrder");
        Assert.Equal(["t", "failure"], MappingKeys(ofOrder));
        Assert.Equal("#/components/schemas/Order", document.Schema("ResultOfOrderOrder")["allOf"]![1]!["$ref"]!.GetValue<string>());

        // Result<int>: the T case is written as a number, so it carries no tag and the union has no discriminator.
        var ofInt = document.Schema("ResultOfint");
        Assert.Null(ofInt["discriminator"]);
        var oneOf = ofInt["oneOf"]!.AsArray();
        Assert.Equal("integer", oneOf[0]!["type"]!.GetValue<string>());
        Assert.Equal("#/components/schemas/ResultOfintFailure", oneOf[1]!["$ref"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_recursive_union_refers_to_its_own_component()
    {
        var document = await OpenApiDocuments.GenerateAsync();

        Assert.Equal(["leaf", "node"], MappingKeys(document.Schema("Tree")));
        Assert.Equal("#/components/schemas/Tree", document.Schema("Node")["properties"]!["left"]!["$ref"]!.GetValue<string>());
        Assert.DoesNotContain(document.Schemas, p => p.Key.StartsWith("Tree", StringComparison.Ordinal) && char.IsDigit(p.Key[^1]));
    }

    [Fact]
    public async Task A_union_property_refers_to_the_union_component()
    {
        var document = await OpenApiDocuments.GenerateAsync();

        Assert.Equal("#/components/schemas/Pet", document.Schema("Owner")["properties"]!["pet"]!["$ref"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_case_of_unknown_shape_makes_the_union_anyOf()
    {
        var document = await OpenApiDocuments.GenerateAsync();
        var loose = document.Schema("Loose");

        Assert.Null(loose["oneOf"]);
        Assert.Null(loose["discriminator"]);
        Assert.Equal(["#/components/schemas/LooseSensor", "#/components/schemas/JsonElement"], Refs(loose["anyOf"]));
    }

    [Fact]
    public async Task A_union_read_through_the_classifier_is_left_as_is()
    {
        var document = await OpenApiDocuments.GenerateAsync();
        var incoming = document.Schema("IncomingPet");

        Assert.Equal(["#/components/schemas/Cat", "#/components/schemas/Dog"], Refs(incoming["anyOf"]));
        Assert.Null(incoming["oneOf"]);
        Assert.Null(incoming["discriminator"]);
    }

    [Fact]
    public async Task Tags_named_on_a_converter_registered_on_the_options_are_used()
    {
        var document = await OpenApiDocuments.GenerateAsync();
        var foreign = document.Schema("ForeignPet");

        Assert.Equal("species", foreign["discriminator"]!["propertyName"]!.GetValue<string>());
        Assert.Equal(["cat", "canine"], MappingKeys(foreign));
        AssertTag(document.Schema("ForeignPetDog")["allOf"]![0]!, "species", "canine");
    }

    [Fact]
    public async Task Without_schema_components_the_cases_stay_inline_and_there_is_no_discriminator()
    {
        var document = await OpenApiDocuments.GenerateAsync(openApi: options => options.CreateSchemaReferenceId = _ => null);
        var pet = document.Root["paths"]!["/pets"]!["post"]!["requestBody"]!["content"]!["application/json"]!["schema"]!;

        Assert.Null(document.Root["components"]?["schemas"]);
        Assert.Null(pet["discriminator"]);
        var oneOf = pet["oneOf"]!.AsArray();
        Assert.Equal(2, oneOf.Count);
        AssertTag(oneOf[0]!["allOf"]![0]!, "kind", "cat");
        Assert.Equal("object", oneOf[0]!["allOf"]![1]!["type"]!.GetValue<string>());
    }

    [Fact]
    public async Task Without_AddTaggedUnions_a_tagged_union_has_an_empty_schema()
    {
        var document = await OpenApiDocuments.GenerateAsync(taggedUnions: false);

        var pet = document.Schema("Pet");
        Assert.Null(pet["oneOf"]);
        Assert.Null(pet["anyOf"]);
        Assert.Null(pet["type"]);
        Assert.DoesNotContain("PetCat", document.Schemas.Select(p => p.Key));
    }

    [Fact]
    public async Task OpenApi_3_0_writes_the_tag_as_a_one_value_enum()
    {
        var document = await OpenApiDocuments.GenerateAsync(OpenApiSpecVersion.OpenApi3_0);

        Assert.StartsWith("3.0", document.Root["openapi"]!.GetValue<string>(), StringComparison.Ordinal);
        var tag = document.Schema("PetCat")["allOf"]![0]!["properties"]!["kind"]!;
        Assert.Null(tag["const"]);
        Assert.Equal(["cat"], tag["enum"]!.AsArray().Select(n => n!.GetValue<string>()));
        Assert.Equal(["cat", "dog"], MappingKeys(document.Schema("Pet")));
    }

    [Theory]
    [InlineData(OpenApiSpecVersion.OpenApi3_1, "3.1")]
    [InlineData(OpenApiSpecVersion.OpenApi3_2, "3.2")]
    public async Task OpenApi_3_1_and_later_write_the_tag_as_const_and_enum(OpenApiSpecVersion version, string prefix)
    {
        var document = await OpenApiDocuments.GenerateAsync(version);

        Assert.StartsWith(prefix, document.Root["openapi"]!.GetValue<string>(), StringComparison.Ordinal);
        var tag = document.Schema("PetCat")["allOf"]![0]!["properties"]!["kind"]!;
        Assert.Equal("cat", tag["const"]!.GetValue<string>());
        Assert.Equal(["cat"], tag["enum"]!.AsArray().Select(n => n!.GetValue<string>()));
        Assert.Equal(["cat", "dog"], MappingKeys(document.Schema("Pet")));
    }

    private static void AssertTag(JsonNode tagSchema, string propertyName, string tag)
    {
        Assert.Equal("object", tagSchema["type"]!.GetValue<string>());
        Assert.Equal([propertyName], tagSchema["required"]!.AsArray().Select(n => n!.GetValue<string>()));
        var properties = tagSchema["properties"]!.AsObject();
        Assert.Equal([propertyName], properties.Select(p => p.Key));
        Assert.Equal("string", properties[propertyName]!["type"]!.GetValue<string>());
        Assert.Equal([tag], properties[propertyName]!["enum"]!.AsArray().Select(n => n!.GetValue<string>()));
    }

    private static List<string> Refs(JsonNode? array) =>
        array!.AsArray().Select(n => n!["$ref"]!.GetValue<string>()).ToList();

    private static List<string> MappingKeys(JsonObject union) =>
        union["discriminator"]!["mapping"]!.AsObject().Select(p => p.Key).ToList();
}
