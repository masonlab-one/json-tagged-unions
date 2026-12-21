using Microsoft.AspNetCore.OpenApi;

namespace MasonLab.Json.TaggedUnions.OpenApi;

/// <summary>Adds tagged-union schemas to an OpenAPI document of Microsoft.AspNetCore.OpenApi.</summary>
public static class TaggedUnionOpenApiOptionsExtensions
{
    /// <summary>
    /// Describes every union that has a generated <see cref="JsonTaggedUnionConverter{TUnion}"/> with the tags that
    /// converter writes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The union becomes <c>oneOf</c> its cases. Each object case is a component named after the union and the case
    /// (<c>PetCat</c>): <c>allOf</c> the tag property, a required string with the case's tag as its only value, and the
    /// case type's own schema, which is left unchanged. When every case is an object, the union also gets a
    /// <c>discriminator</c> on the tag property, with a mapping from each tag to its case component.
    /// </para>
    /// <para>
    /// A union with a string, number, Boolean or array case keeps <c>oneOf</c> but gets no discriminator: those values
    /// carry no tag property. Unions read through <see cref="JsonUnionTagClassifier"/> are left as Microsoft.AspNetCore.OpenApi
    /// describes them, since they are written without tags.
    /// </para>
    /// </remarks>
    /// <param name="options">The options of one OpenAPI document, as passed to <c>AddOpenApi</c>.</param>
    /// <returns><paramref name="options"/>, for chaining.</returns>
    /// <example>
    /// <code>
    /// builder.Services.AddOpenApi(options => options.AddTaggedUnions());
    /// </code>
    /// </example>
    public static OpenApiOptions AddTaggedUnions(this OpenApiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.AddSchemaTransformer(new TaggedUnionSchemaTransformer());
    }
}
