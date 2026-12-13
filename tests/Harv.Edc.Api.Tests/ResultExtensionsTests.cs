using System.Text.Json;
using Harv.Edc.Api.Features.Shared;
using Harv.Edc.BuildingBlocks.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.Api.Tests;

public sealed class ResultExtensionsTests
{
    [Fact]
    public async Task ToOk_MapsNotFoundFailureToProblemDetails()
    {
        var response = Result<Sample>.Fail(new Error.NotFound()).ToOk();
        var context = CreateContext();

        await response.ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        using var body = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal("not_found", body.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task ToOk_MapsValidationFailureToProblemDetailsWithFieldErrors()
    {
        IReadOnlyDictionary<string, string[]> errors = new Dictionary<string, string[]>
        {
            ["Name"] = ["Name is required."],
        };
        var response = Result<Sample>.Fail(new Error.Validation(errors)).ToOk();
        var context = CreateContext();

        await response.ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        using var body = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal("validation_failed", body.RootElement.GetProperty("code").GetString());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("Name", out _));
    }

    [Fact]
    public async Task ToCreatedAt_MapsSuccessAndLocation()
    {
        var response = Result<Sample>.Ok(new Sample()).ToCreatedAt(_ => "/api/samples/123");
        var context = CreateContext();

        await response.ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status201Created, context.Response.StatusCode);
        Assert.Equal("/api/samples/123", context.Response.Headers.Location.ToString());
    }

    [Fact]
    public async Task ToNoContent_MapsFailureWithoutReturningNoContent()
    {
        var response = Result<Sample>.Fail(new Error.NotFound()).ToNoContent();
        var context = CreateContext();

        await response.ExecuteAsync(context);

        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
    }

    private static DefaultHttpContext CreateContext()
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddProblemDetails()
            .BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };
        context.Response.Body = new MemoryStream();
        return context;
    }

    private sealed record Sample;
}
