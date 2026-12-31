using CemBackend.Application.Abstractions.Caching;
using CemBackend.Application.Abstractions.Data;
using CemBackend.Domain.Notes;
using CemBackend.Infrastructure.Caching;
using CemBackend.Infrastructure.Outbox;
using CemBackend.Infrastructure.Repositories;
using CemBackend.Infrastructure.Time;
using CemBackend.SharedKernel;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CemBackend.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("Set ConnectionStrings__Database to a PostgreSQL connection string.");
        services.AddOptions<OutboxOptions>().Bind(configuration.GetSection("Outbox"))
            .Validate(options => options.IntervalInSeconds is > 0 and <= 86400 && options.BatchSize > 0
                && options.MaxAttempts > 0 && options.RetryDelaySeconds is > 0 and <= 86400,
                "Outbox settings must be positive. Delays cannot exceed one day.")
            .ValidateOnStart();
        services.AddSingleton<OutboxProcessor>();
        services.AddHostedService<OutboxWorker>();
        if (configuration.GetConnectionString("Redis") is { Length: > 0 } redis)
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redis;
                options.InstanceName = "CemBackend:";
            });
        }
        else
        {
            services.AddDistributedMemoryCache();
        }
        services.AddSingleton<ICacheService, CacheService>();
        SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
        services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();
        services.AddDbContext<ApplicationDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<INoteRepository, NoteRepository>();
        return services;
    }
}
