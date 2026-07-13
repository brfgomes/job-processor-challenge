using JobProcessor.Application.Abstractions;
using JobProcessor.Infrastructure.Messaging;
using JobProcessor.Infrastructure.Persistence;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace JobProcessor.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMongoPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        JobClassMap.Register();

        services.AddOptions<MongoOptions>()
            .Bind(configuration.GetSection(MongoOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.ConnectionString), "Mongo:ConnectionString must be configured.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.Database), "Mongo:Database must be configured.")
            .ValidateOnStart();

        services.AddSingleton<IMongoClient>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<MongoOptions>>().Value;
            return new MongoClient(options.ConnectionString);
        });

        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<MongoOptions>>().Value;
            return sp.GetRequiredService<IMongoClient>().GetDatabase(options.Database);
        });

        services.AddSingleton<IJobRepository, MongoJobRepository>();

        return services;
    }

    public static IServiceCollection AddMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RabbitMqOptions>()
            .Bind(configuration.GetSection(RabbitMqOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Host), "RabbitMq:Host must be configured.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.Username), "RabbitMq:Username must be configured.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.Password), "RabbitMq:Password must be configured.")
            .ValidateOnStart();

        services.AddMassTransit(busConfigurator =>
        {
            busConfigurator.UsingRabbitMq((context, busFactoryConfigurator) =>
            {
                var options = context.GetRequiredService<IOptions<RabbitMqOptions>>().Value;

                busFactoryConfigurator.Host(options.Host, options.VirtualHost, hostConfigurator =>
                {
                    hostConfigurator.Username(options.Username);
                    hostConfigurator.Password(options.Password);
                });

                busFactoryConfigurator.ConfigureEndpoints(context);
            });
        });

        services.AddScoped<IJobQueue, MassTransitJobQueue>();

        return services;
    }
}
