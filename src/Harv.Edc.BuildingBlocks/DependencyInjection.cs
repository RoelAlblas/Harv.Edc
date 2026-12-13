using System.Reflection;
using Harv.Edc.BuildingBlocks.Requests;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.BuildingBlocks;

public static class DependencyInjection
{
    public static IServiceCollection AddRequestHandlersFromAssembly(
        this IServiceCollection services,
        Assembly assembly)
    {
        var implementations = assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(contract => contract.IsGenericType &&
                    contract.GetGenericTypeDefinition() == typeof(IRequestHandler<,>))
                .Select(contract => (Contract: contract, Implementation: type)))
            .ToArray();

        var requestTypes = assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false })
            .Where(type => type.GetInterfaces().Any(contract => contract.IsGenericType &&
                contract.GetGenericTypeDefinition() == typeof(IRequest<>)))
            .ToArray();

        foreach (var (contract, implementation) in implementations)
        {
            services.AddScoped(contract, implementation);
            services.AddScoped(implementation);
        }

        services.AddSingleton(new RequestHandlerRegistry(
            requestTypes,
            implementations.Select(item => item.Contract)));
        return services;
    }

    public static IServiceCollection AddValidatorsFromAssembly(
        this IServiceCollection services,
        Assembly assembly)
    {
        var implementations = assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(contract => contract.IsGenericType &&
                    contract.GetGenericTypeDefinition() == typeof(IRequestValidator<>))
                .Select(contract => (Contract: contract, Implementation: type)));

        foreach (var (contract, implementation) in implementations)
            services.AddScoped(contract, implementation);

        return services;
    }

    public static void ValidateRequestHandlers(this IServiceProvider serviceProvider)
    {
        var registry = serviceProvider.GetRequiredService<RequestHandlerRegistry>();
        var missingHandlers = registry.RequestTypes
            .Where(requestType => !registry.HandlerRequestTypes.Contains(requestType))
            .ToArray();
        if (missingHandlers.Length > 0)
        {
            var names = string.Join(", ", missingHandlers.Select(type => type.FullName));
            throw new InvalidOperationException($"No handler registered for application request(s): {names}.");
        }

        foreach (var (requestType, handlerTypes) in registry.HandlersByRequest)
        {
            if (handlerTypes.Length > 1)
            {
                var names = string.Join(", ", handlerTypes.Select(type => type.FullName));
                throw new InvalidOperationException(
                    $"Multiple handlers registered for request '{requestType.FullName}': {names}.");
            }
        }
    }
}

public sealed class RequestHandlerRegistry
{
    public RequestHandlerRegistry(IEnumerable<Type> requestTypes, IEnumerable<Type> handlerContracts)
    {
        HandlersByRequest = handlerContracts
            .GroupBy(contract => contract.GetGenericArguments()[0])
            .ToDictionary(group => group.Key, group => group.ToArray());
        HandlerRequestTypes = HandlersByRequest.Keys.ToHashSet();
        RequestTypes = requestTypes.ToHashSet();
    }

    public Dictionary<Type, Type[]> HandlersByRequest { get; }
    public HashSet<Type> HandlerRequestTypes { get; }
    public HashSet<Type> RequestTypes { get; }
}
