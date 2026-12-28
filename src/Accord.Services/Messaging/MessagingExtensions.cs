using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Accord.Services.Messaging;

public static class MessagingExtensions
{
    // Run after AutoRegisterInject so missing or ambiguous request handlers fail at startup.
    public static IServiceCollection AddMessageRoutes(this IServiceCollection services, params Assembly[] assemblies)
    {
        var registrations = services.Where(service => !service.IsKeyedService)
            .CountBy(service => service.ServiceType)
            .ToDictionary();
        var routes = new Dictionary<Type, MessageRoute>();

        foreach (var type in assemblies.Distinct().SelectMany(assembly => assembly.GetTypes()))
        {
            if (type.IsAbstract || type.ContainsGenericParameters)
                continue;

            foreach (var contract in type.GetInterfaces())
            {
                Type route;
                if (contract == typeof(IRequest))
                {
                    RequireSingleHandler(typeof(IRequestHandler<>).MakeGenericType(type));
                    route = typeof(RequestRoute<>).MakeGenericType(type);
                }
                else if (contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IRequest<>))
                {
                    var response = contract.GenericTypeArguments[0];
                    RequireSingleHandler(typeof(IRequestHandler<,>).MakeGenericType(type, response));
                    route = typeof(RequestRoute<,>).MakeGenericType(type, response);
                }
                else if (contract == typeof(INotification))
                {
                    route = typeof(NotificationRoute<>).MakeGenericType(type);
                }
                else
                {
                    continue;
                }

                if (!routes.TryAdd(type, (MessageRoute)Activator.CreateInstance(route)!))
                    throw new InvalidOperationException($"{type} implements multiple message contracts.");
            }
        }

        return services.AddSingleton(routes.ToFrozenDictionary());

        void RequireSingleHandler(Type handlerType)
        {
            var count = registrations.GetValueOrDefault(handlerType);
            if (count != 1)
                throw new InvalidOperationException($"Expected one registration for {handlerType}, found {count}.");
        }
    }
}