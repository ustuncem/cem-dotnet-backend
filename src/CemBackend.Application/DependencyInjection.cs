using CemBackend.Application.Abstractions.Behaviors;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CemBackend.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var application = typeof(DependencyInjection).Assembly;
        services.AddLogging();
        services.AddMediatR(options =>
        {
            options.RegisterServicesFromAssembly(application);
            options.AddOpenBehavior(typeof(RequestLoggingPipelineBehavior<,>));
            options.AddOpenBehavior(typeof(ValidationPipelineBehavior<,>));
            options.AddOpenBehavior(typeof(QueryCachingPipelineBehavior<,>));
        });
        services.AddValidatorsFromAssembly(application, includeInternalTypes: true);
        return services;
    }
}
