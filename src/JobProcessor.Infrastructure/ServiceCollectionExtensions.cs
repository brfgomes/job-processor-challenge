using JobProcessor.Application.Abstractions;
using JobProcessor.Infrastructure.Messaging;
using JobProcessor.Infrastructure.Persistence;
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

    public static IServiceCollection AddNoOpJobQueue(this IServiceCollection services)
    {
        services.AddSingleton<IJobQueue, NoOpJobQueue>();
        return services;
    }
}
