using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace MasonLab.Json.TaggedUnions.OpenApi.Tests;

/// <summary>Generates the OpenAPI document of a small in-process API that uses every test union.</summary>
internal static class OpenApiDocuments
{
    public static async Task<GeneratedDocument> GenerateAsync(
        OpenApiSpecVersion version = OpenApiSpecVersion.OpenApi3_1,
        Action<JsonSerializerOptions>? json = null,
        bool taggedUnions = true,
        Action<OpenApiOptions>? openApi = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(new ForeignPetJsonConverter());
            json?.Invoke(options.SerializerOptions);
        });
        builder.Services.AddOpenApi(options =>
        {
            options.OpenApiVersion = version;
            if (taggedUnions)
            {
                options.AddTaggedUnions();
            }

            openApi?.Invoke(options);
        });

        await using var app = builder.Build();
        app.MapOpenApi();
        app.MapPost("/pets", (Pet pet) => pet);
        app.MapGet("/animals", () => (Animal)new Cat("Tom", 9));
        app.MapGet("/services", () => (Service)new Cat("Tom", 9));
        app.MapPost("/readings", (Reading reading) => reading);
        app.MapGet("/nests", () => (Nest)new Sensor("t1", 21.5));
        app.MapGet("/outers", () => (Outer)new Sensor("t1", 21.5));
        app.MapGet("/orders", () => (Result<Order>)new Order(1, 9.5m));
        app.MapGet("/counts", () => (Result<int>)3);
        app.MapGet("/trees", () => (Tree)new Leaf(1));
        app.MapGet("/owners", () => new Owner("North Shelter", new Dog("Rex", true)));
        app.MapGet("/loose", () => (Loose)new Sensor("t1", 21.5));
        app.MapPost("/incoming", (IncomingPet pet) => Results.NoContent());
        app.MapGet("/cats", () => new Cat("Tom", 9));
        app.MapGet("/foreign", () => (ForeignPet)new Dog("Rex", true));
        await app.StartAsync(TestContext.Current.CancellationToken);
        try
        {
            using var client = app.GetTestClient();
            var text = await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), TestContext.Current.CancellationToken);
            var serializerOptions = app.Services.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
            return new GeneratedDocument(text, JsonNode.Parse(text)!.AsObject(), serializerOptions);
        }
        finally
        {
            await app.StopAsync(TestContext.Current.CancellationToken);
        }
    }
}
