using InventoryHold.Domain.Abstractions;
using InventoryHold.Domain.Configuration;
using InventoryHold.Domain.Repositories;
using InventoryHold.Domain.Services;
using InventoryHold.Infrastructure.BackgroundJobs;
using InventoryHold.Infrastructure.Caching;
using InventoryHold.Infrastructure.Configuration;
using InventoryHold.Infrastructure.Messaging;
using InventoryHold.Infrastructure.Persistence;
using InventoryHold.Infrastructure.Seed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InventoryHold.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInventoryHoldInfrastructure(
        this IServiceCollection services, IConfiguration config)
    {
        services.Configure<MongoOptions>(config.GetSection(MongoOptions.SectionName));
        services.Configure<RedisOptions>(config.GetSection(RedisOptions.SectionName));
        services.Configure<RabbitMqOptions>(config.GetSection(RabbitMqOptions.SectionName));
        services.Configure<HoldOptions>(config.GetSection(HoldOptions.SectionName));

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<MongoContext>();

        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IHoldRepository, HoldRepository>();

        services.AddSingleton<ICacheStore, RedisCacheStore>();
        services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();

        services.AddScoped<IHoldService, HoldService>();
        services.AddScoped<IInventoryService, InventoryService>();

        services.AddHostedService<MongoIndexInitializer>();
        services.AddHostedService<InventorySeeder>();
        services.AddHostedService<ExpiredHoldSweeper>();

        return services;
    }
}
