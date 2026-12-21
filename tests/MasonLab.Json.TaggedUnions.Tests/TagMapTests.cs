using System.Text.Json;
using System.Text.Json.Serialization;

namespace MasonLab.Json.TaggedUnions.Tests;

public sealed class TagMapTests
{
    [Fact]
    public void A_generated_converter_exposes_its_tags_and_case_types()
    {
        var map = JsonUnionTagMap.FromConverter(new PetJsonConverter());

        Assert.NotNull(map);
        Assert.Equal(typeof(Pet), map.UnionType);
        Assert.Equal("kind", map.PropertyName);
        Assert.Equal([typeof(Cat), typeof(Dog)], map.CaseTypes);
        var camel = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        Assert.Equal("cat", map.GetTag(0, camel));
        Assert.Equal("dog", map.GetTag(1, camel));
    }

    [Fact]
    public void Untagged_cases_have_no_tag()
    {
        var map = JsonUnionTagMap.FromConverter(new ReadingJsonConverter())!;

        Assert.Equal([typeof(int), typeof(string), typeof(bool), typeof(Sensor), typeof(int[])], map.CaseTypes);
        Assert.Equal([null, null, null, "Sensor", null], Enumerable.Range(0, 5).Select(i => map.GetTag(i, JsonSerializerOptions.Default)));
    }

    [Fact]
    public void A_generic_converter_exposes_the_case_types_of_its_type_argument()
    {
        var map = JsonUnionTagMap.FromConverter(new ResultJsonConverter<Order>())!;

        Assert.Equal([typeof(Order), typeof(Failure)], map.CaseTypes);
        Assert.Equal("T", map.GetTag(0, JsonSerializerOptions.Default));
    }

    [Fact]
    public void Tags_named_on_the_converter_win()
    {
        var map = JsonUnionTagMap.FromConverter(new ForeignJsonConverter())!;

        Assert.Equal(typeof(Foreign), map.UnionType);
        Assert.Equal("species", map.PropertyName);
        Assert.Equal([typeof(Cat), typeof(Dog)], map.CaseTypes);
        Assert.Equal("feline", map.GetTag(0, JsonSerializerOptions.Default));
    }

    [Fact]
    public void Other_converters_have_no_map()
    {
        Assert.Null(JsonUnionTagMap.FromConverter(null));
        Assert.Null(JsonUnionTagMap.FromConverter(new JsonStringEnumConverter()));
        Assert.Null(JsonUnionTagMap.FromConverter(JsonSerializerOptions.Default.GetConverter(typeof(int))));
    }

    [Fact]
    public void A_map_built_without_case_types_has_none()
    {
        var map = new JsonUnionTagMap(typeof(Pet), "kind", ["Cat", "Dog"], [true, true]);

        Assert.Empty(map.CaseTypes);
    }

    [Fact]
    public void Case_types_must_match_the_cases()
    {
        Assert.Throws<ArgumentException>(() => new JsonUnionTagMap(typeof(Pet), "kind", [typeof(Cat)], ["Cat", "Dog"], [true, true]));
    }
}
