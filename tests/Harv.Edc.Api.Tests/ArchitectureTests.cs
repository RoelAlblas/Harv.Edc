using System.Xml.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Harv.Edc.Application;
using Harv.Edc.BuildingBlocks;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Infrastructure.Persistence;

namespace Harv.Edc.Api.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void ApplicationRequests_HaveExactlyOneRegisteredHandler()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        using var provider = services.BuildServiceProvider();

        provider.ValidateRequestHandlers();

        var registry = provider.GetRequiredService<RequestHandlerRegistry>();
        Assert.Equal(registry.RequestTypes.Count, registry.HandlersByRequest.Count);
        Assert.All(registry.RequestTypes, requestType =>
        {
            var contract = Assert.Single(registry.HandlersByRequest[requestType]);
            var response = contract.GetGenericArguments()[1];
            Assert.True(response.IsGenericType);
            Assert.Equal(typeof(Result<>), response.GetGenericTypeDefinition());
            Assert.EndsWith("Result", response.GetGenericArguments()[0].Name);
        });
    }

    [Fact]
    public void RequestWithoutHandler_FailsWithRequestTypeInMessage()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new RequestHandlerRegistry([typeof(UnhandledRequest)], []));
        using var provider = services.BuildServiceProvider();

        var error = Assert.Throws<InvalidOperationException>(provider.ValidateRequestHandlers);

        Assert.Contains(typeof(UnhandledRequest).FullName!, error.Message);
    }

    [Fact]
    public void DuplicateHandlers_FailWithRequestTypeInMessage()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new RequestHandlerRegistry(
            [typeof(HandledRequest)],
            [typeof(IRequestHandler<HandledRequest, string>), typeof(IRequestHandler<HandledRequest, string>)]));
        using var provider = services.BuildServiceProvider();

        var error = Assert.Throws<InvalidOperationException>(provider.ValidateRequestHandlers);

        Assert.Contains(typeof(HandledRequest).FullName!, error.Message);
        Assert.Contains("Multiple handlers", error.Message);
    }

    [Fact]
    public void ProductionProjects_UseOnlyApprovedProjectReferences()
    {
        var apiAssembly = typeof(Program).Assembly;
        var repositoryRoot = FindRepositoryRoot(apiAssembly.Location);
        var expectedReferences = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Harv.Edc.Api"] = ["Harv.Edc.Application", "Harv.Edc.BuildingBlocks", "Harv.Edc.Contracts", "Harv.Edc.Infrastructure"],
            ["Harv.Edc.Application"] = ["Harv.Edc.BuildingBlocks", "Harv.Edc.Contracts", "Harv.Edc.Domain"],
            ["Harv.Edc.BuildingBlocks"] = [],
            ["Harv.Edc.Contracts"] = [],
            ["Harv.Edc.Domain"] = [],
            ["Harv.Edc.Infrastructure"] = ["Harv.Edc.Application"],
        };

        foreach (var (projectName, expected) in expectedReferences)
        {
            var projectFile = Path.Combine(repositoryRoot, "src", projectName, $"{projectName}.csproj");
            var actual = XDocument.Load(projectFile)
                .Descendants("ProjectReference")
                .Select(reference => Path.GetFileNameWithoutExtension((string?)reference.Attribute("Include")))
                .Order(StringComparer.Ordinal)
                .ToArray();

            Assert.Equal(expected.Order(StringComparer.Ordinal), actual);
        }
    }

    private static string FindRepositoryRoot(string assemblyPath)
    {
        DirectoryInfo? directory = new(Path.GetDirectoryName(assemblyPath)!);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Harv.Edc.slnx")))
            directory = directory.Parent;

        return directory?.FullName ?? throw new DirectoryNotFoundException(
            $"Could not locate Harv.Edc.slnx above '{assemblyPath}'.");
    }

    private sealed record UnhandledRequest : IRequest<string>;

    private sealed record HandledRequest : IRequest<string>;
}
