using System.Text.Json;
using System.Text.Json.Serialization;

namespace MasonLab.Json.TaggedUnions.Tests;

public sealed class RoundTripTests
{
    private static readonly JsonSerializerOptions Options = new();

    [Fact]
    public void Object_cases_are_written_with_the_tag_first()
    {
        Assert.Equal("""{"kind":"cat","Name":"Tom","Lives":9}""", JsonSerializer.Serialize<Pet>(new Cat("Tom", 9), Options));
        Assert.Equal("""{"kind":"Dog","Name":"Rex","GoodBoy":true}""", JsonSerializer.Serialize<Pet>(new Dog("Rex", true), Options));
    }

    [Fact]
    public void Object_cases_round_trip()
    {
        Pet cat = new Cat("Tom", 9);
        Pet dog = new Dog("Rex", true);
        Assert.Equal(cat.Value, RoundTrip(cat).Value);
        Assert.Equal(dog.Value, RoundTrip(dog).Value);
    }

    [Fact]
    public void The_default_tag_property_is_dollar_type()
    {
        Assert.Equal("""{"$type":"Cat","Name":"Tom","Lives":9}""", JsonSerializer.Serialize<Animal>(new Cat("Tom", 9), Options));
        Assert.IsType<Dog>(JsonSerializer.Deserialize<Animal>("""{"$type":"Dog","Name":"Rex","GoodBoy":false}""", Options).Value);
    }

    [Fact]
    public void The_tag_may_come_last_or_in_the_middle()
    {
        Assert.Equal(new Dog("Rex", true), JsonSerializer.Deserialize<Pet>("""{"Name":"Rex","GoodBoy":true,"kind":"Dog"}""", Options).Value);
        Assert.Equal(new Cat("Tom", 9), JsonSerializer.Deserialize<Pet>("""{"Name":"Tom","kind":"cat","Lives":9}""", Options).Value);
    }

    [Fact]
    public void A_nested_object_with_a_property_named_like_the_tag_is_ignored()
    {
        var json = """{"Owner":{"kind":"Dog"},"Name":"Tom","kind":"cat","Lives":9}""";
        Assert.Equal(new Cat("Tom", 9), JsonSerializer.Deserialize<Pet>(json, Options).Value);
    }

    [Fact]
    public async Task Streams_read_the_tag_across_buffer_boundaries()
    {
        var options = new JsonSerializerOptions { DefaultBufferSize = 16 };
        var json = """{"Name":"a name long enough to cross several buffers","GoodBoy":true,"kind":"Dog"}"""u8.ToArray();
        using var stream = new MemoryStream(json);
        var pet = await JsonSerializer.DeserializeAsync<Pet>(stream, options, TestContext.Current.CancellationToken);
        Assert.IsType<Dog>(pet.Value);
    }

    [Fact]
    public void Unknown_tag_names_the_tag_and_the_expected_values()
    {
        var error = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Pet>("""{"kind":"cow","Name":"Daisy"}""", Options));
        Assert.Contains("Unknown 'kind' value 'cow' for union 'Pet'", error.Message, StringComparison.Ordinal);
        Assert.Contains("'cat', 'Dog'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Missing_tag_is_an_error()
    {
        var error = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Pet>("""{"Name":"Tom","Lives":9}""", Options));
        Assert.Contains("has no 'kind' property", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_tag_that_is_not_a_string_is_an_error()
    {
        var error = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Pet>("""{"kind":1}""", Options));
        Assert.Contains("must be a string", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Primitive_cases_are_written_untagged_and_picked_by_token()
    {
        Assert.Equal("42", JsonSerializer.Serialize<Reading>(42, Options));
        Assert.Equal("\"hi\"", JsonSerializer.Serialize<Reading>("hi", Options));
        Assert.Equal("true", JsonSerializer.Serialize<Reading>(true, Options));
        Assert.Equal("[1,2]", JsonSerializer.Serialize<Reading>(new[] { 1, 2 }, Options));
        Assert.Equal("""{"$type":"Sensor","Id":"t1","Celsius":21.5}""", JsonSerializer.Serialize<Reading>(new Sensor("t1", 21.5), Options));

        Assert.Equal(42, JsonSerializer.Deserialize<Reading>("42", Options).Value);
        Assert.Equal("hi", JsonSerializer.Deserialize<Reading>("\"hi\"", Options).Value);
        Assert.Equal(false, JsonSerializer.Deserialize<Reading>("false", Options).Value);
        Assert.Equal([3, 4], Assert.IsType<int[]>(JsonSerializer.Deserialize<Reading>("[3,4]", Options).Value));
        Assert.Equal(new Sensor("t1", 21.5), JsonSerializer.Deserialize<Reading>("""{"Celsius":21.5,"$type":"Sensor","Id":"t1"}""", Options).Value);
    }

    [Fact]
    public void A_token_no_case_reads_is_an_error()
    {
        var error = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Pet>("12", Options));
        Assert.Contains("No case of union 'Pet' reads a JSON number", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Null_and_default_unions()
    {
        Assert.Equal("null", JsonSerializer.Serialize(default(Pet), Options));
        Assert.Null(JsonSerializer.Deserialize<Pet>("null", Options).Value);
    }

    [Fact]
    public void A_nullable_case_takes_json_null()
    {
        Assert.Equal("5", JsonSerializer.Serialize<Maybe>((int?)5, Options));
        Assert.Equal(5, JsonSerializer.Deserialize<Maybe>("5", Options).Value);
        Assert.Null(JsonSerializer.Deserialize<Maybe>("null", Options).Value);
    }

    [Fact]
    public void Nested_tagged_union_keeps_both_tags()
    {
        Outer outer = new Inner(new Cat("Tom", 9));
        var json = JsonSerializer.Serialize(outer, Options);
        Assert.Equal("""{"kind":"Inner","type":"Cat","Name":"Tom","Lives":9}""", json);
        var back = JsonSerializer.Deserialize<Outer>(json, Options);
        Assert.Equal(new Cat("Tom", 9), Assert.IsType<Inner>(back.Value).Value);
    }

    [Fact]
    public void Nested_untagged_union_of_primitives_is_picked_by_token()
    {
        Outer number = new Scalar(7L);
        Outer text = new Scalar("seven");
        Assert.Equal("7", JsonSerializer.Serialize(number, Options));
        Assert.Equal(7L, Assert.IsType<Scalar>(JsonSerializer.Deserialize<Outer>("7", Options).Value).Value);
        Assert.Equal("seven", Assert.IsType<Scalar>(RoundTrip(text).Value).Value);
        Assert.Equal(new Sensor("t", 1), JsonSerializer.Deserialize<Outer>("""{"kind":"Sensor","Id":"t","Celsius":1}""", Options).Value);
    }

    [Fact]
    public void Generic_union_tags_the_type_parameter_case_with_its_name()
    {
        Result<Order> ok = new Order(1, 9.5m);
        Result<Order> failed = new Failure("Declined", "Card declined");
        Assert.Equal("""{"$type":"T","Number":1,"Total":9.5}""", JsonSerializer.Serialize(ok, Options));
        Assert.Equal("""{"$type":"failure","Code":"Declined","Message":"Card declined"}""", JsonSerializer.Serialize(failed, Options));
        Assert.Equal(ok.Value, RoundTrip(ok).Value);
        Assert.Equal(failed.Value, RoundTrip(failed).Value);
    }

    [Fact]
    public void Generic_union_with_a_primitive_argument_writes_it_untagged()
    {
        Result<int> ok = 5;
        Assert.Equal("5", JsonSerializer.Serialize(ok, Options));
        Assert.Equal(5, JsonSerializer.Deserialize<Result<int>>("5", Options).Value);
        Assert.IsType<Failure>(JsonSerializer.Deserialize<Result<int>>("""{"$type":"failure","Code":"x","Message":"y"}""", Options).Value);
    }

    [Fact]
    public void Generic_case_type_is_named_without_its_arity()
    {
        Boxed boxed = new Box<int>(3);
        Assert.Equal("""{"$type":"Box","Content":3}""", JsonSerializer.Serialize(boxed, Options));
        Assert.Equal(new Box<int>(3), RoundTrip(boxed).Value);
    }

    [Theory]
    [InlineData("camel", """{"kind":"cat","name":"Tom","lives":9}""", """{"kind":"dog","name":"Rex","goodBoy":true}""")]
    [InlineData("kebab", """{"kind":"cat","name":"Tom","lives":9}""", """{"kind":"dog","name":"Rex","good-boy":true}""")]
    [InlineData("snake", """{"kind":"cat","name":"Tom","lives":9}""", """{"kind":"dog","name":"Rex","good_boy":true}""")]
    public void Naming_policy_converts_default_tags_but_not_named_ones_or_the_property(string policy, string catJson, string dogJson)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = policy switch
            {
                "camel" => JsonNamingPolicy.CamelCase,
                "kebab" => JsonNamingPolicy.KebabCaseLower,
                _ => JsonNamingPolicy.SnakeCaseLower,
            },
        };
        Assert.Equal(catJson, JsonSerializer.Serialize<Pet>(new Cat("Tom", 9), options));
        Assert.Equal(dogJson, JsonSerializer.Serialize<Pet>(new Dog("Rex", true), options));
        Assert.Equal(new Dog("Rex", true), JsonSerializer.Deserialize<Pet>(dogJson, options).Value);
    }

    [Fact]
    public void Case_insensitive_options_match_tags_ignoring_case()
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        Assert.IsType<Dog>(JsonSerializer.Deserialize<Pet>("""{"kind":"DOG","Name":"Rex","GoodBoy":true}""", options).Value);
    }

    [Fact]
    public void A_case_that_rejects_unknown_properties_never_sees_the_tag()
    {
        Checked strict = new Strict("v");
        var json = JsonSerializer.Serialize(strict, Options);
        Assert.Equal("""{"$type":"Strict","Value":"v"}""", json);
        Assert.Equal(new Strict("v"), RoundTrip(strict).Value);

        var global = new JsonSerializerOptions { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
        Assert.Equal(new Loose("v"), JsonSerializer.Deserialize<Checked>("""{"Value":"v","$type":"Loose"}""", global).Value);
    }

    [Fact]
    public void Derived_case_is_matched_before_its_base()
    {
        Drawing circle = new Circle("c", 2);
        Assert.StartsWith("""{"$type":"Circle",""", JsonSerializer.Serialize(circle, Options), StringComparison.Ordinal);
        Assert.IsType<Circle>(RoundTrip(circle).Value);
    }

    [Fact]
    public void Union_nested_in_a_partial_class_works()
    {
        Holder.NestedPet pet = new Dog("Rex", true);
        Assert.Equal("""{"$type":"Dog","Name":"Rex","GoodBoy":true}""", JsonSerializer.Serialize(pet, Options));
        Assert.Equal(pet.Value, RoundTrip(pet).Value);
    }

    [Fact]
    public void Unions_as_properties_and_indented_output()
    {
        var owner = new Owner("owner-1", new Cat("Tom", 9), new Order(3, 1m));
        var options = new JsonSerializerOptions { WriteIndented = true };
        var json = JsonSerializer.Serialize(owner, options);
        Assert.Contains("\"kind\": \"cat\"", json, StringComparison.Ordinal);
        var back = JsonSerializer.Deserialize<Owner>(json, options)!;
        Assert.Equal(owner.Pet.Value, back.Pet.Value);
        Assert.Equal(owner.LastOrder.Value, back.LastOrder.Value);
    }

    [Fact]
    public void A_case_that_already_writes_the_tag_property_is_an_error()
    {
        var map = new JsonUnionTagMap(typeof(Pet), "Name", ["Cat"], [false]);
        using var stream = new MemoryStream();
        using var writer = new Utf8JsonWriter(stream);
        var error = Assert.Throws<JsonException>(() => map.WriteCase(writer, new Cat("Tom", 9), Info<Cat>(Options), 0));
        Assert.Contains("already writes a 'Name' property", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Tags_that_collide_under_a_naming_policy_are_reported()
    {
        var map = new JsonUnionTagMap(typeof(Pet), "kind", ["Cat", "cat"], [true, false]);
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        Assert.Throws<InvalidOperationException>(() => map.GetTag(0, options));
        Assert.Equal("Cat", map.GetTag(0, Options));
    }

    [Fact]
    public void A_converter_can_tag_a_union_declared_elsewhere()
    {
        var options = new JsonSerializerOptions { Converters = { new ForeignJsonConverter() } };
        Foreign cat = new Cat("Tom", 9);
        Assert.Equal("""{"species":"feline","Name":"Tom","Lives":9}""", JsonSerializer.Serialize(cat, options));
        Assert.Equal(new Dog("Rex", true), JsonSerializer.Deserialize<Foreign>("""{"Name":"Rex","GoodBoy":true,"species":"Dog"}""", options).Value);
    }

    private static T RoundTrip<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, Options), Options)!;

    private static System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> Info<T>(JsonSerializerOptions options)
    {
        options.MakeReadOnly(populateMissingResolver: true);
        return (System.Text.Json.Serialization.Metadata.JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));
    }
}
