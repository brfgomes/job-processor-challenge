using JobProcessor.Application.UseCases;
using JobProcessor.Infrastructure;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Testcontainers.MongoDb;
using Testcontainers.RabbitMq;

namespace JobProcessor.IntegrationTests.Fixtures;

/// <summary>
/// Shared environment for all integration tests: one MongoDB container, one RabbitMQ
/// container, the API hosted in-memory via WebApplicationFactory, and an on-demand
/// worker host built with the same DI wiring as JobProcessor.Worker.
/// </summary>
public sealed class JobProcessorFixture : IAsyncLifetime
{
    private const int RabbitMqAmqpPort = 5672;

    private readonly MongoDbContainer _mongo = new MongoDbBuilder("mongo:7.0")
        .Build();

    // Not "guest": RabbitMQ restricts the guest user to loopback connections, and
    // traffic reaching the container through the mapped port is not loopback.
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:3.13-management")
        .WithUsername("jobprocessor")
        .WithPassword("jobprocessor")
        .Build();

    private WebApplicationFactory<Program>? _apiFactory;
    private IHost? _worker;

    public string MongoConnectionString => _mongo.GetConnectionString();

    public string MongoDatabaseName => "job_processor_it";

    public string RabbitMqHost => _rabbitMq.Hostname;

    public int RabbitMqPort => _rabbitMq.GetMappedPublicPort(RabbitMqAmqpPort);

    public string RabbitMqUsername => "jobprocessor";

    public string RabbitMqPassword => "jobprocessor";

    public HttpClient ApiClient { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_mongo.StartAsync(), _rabbitMq.StartAsync());

        _apiFactory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(BuildSettings()));
            builder.ConfigureServices(WaitForBusStart);
        });

        ApiClient = _apiFactory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        await EnsureWorkerStoppedAsync();

        ApiClient.Dispose();

        if (_apiFactory is not null)
            await _apiFactory.DisposeAsync();

        await _rabbitMq.DisposeAsync();
        await _mongo.DisposeAsync();
    }

    /// <summary>
    /// The worker is started on demand instead of living for the whole fixture so tests
    /// that assert on pre-consumption state (job persisted as Pending, message visible
    /// on the exchange) can run without a competing consumer. Tests in the collection
    /// run sequentially, so toggling the worker between tests is race-free.
    /// </summary>
    public async Task EnsureWorkerRunningAsync()
    {
        if (_worker is not null)
            return;

        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(BuildSettings());

        builder.Services.AddMongoPersistence(builder.Configuration);
        builder.Services.AddJobHandlers();
        builder.Services.AddWorkerMessaging(builder.Configuration);
        builder.Services.AddScoped<ProcessJobUseCase>();
        WaitForBusStart(builder.Services);

        _worker = builder.Build();
        await _worker.StartAsync();
    }

    public async Task EnsureWorkerStoppedAsync()
    {
        if (_worker is null)
            return;

        await _worker.StopAsync();
        _worker.Dispose();
        _worker = null;
    }

    // Without this, host startup returns before the bus is connected and an early
    // publish (or a message published before the receive endpoint is bound) is lost.
    private static void WaitForBusStart(IServiceCollection services) =>
        services.Configure<MassTransitHostOptions>(options =>
        {
            options.WaitUntilStarted = true;
            options.StartTimeout = TimeSpan.FromSeconds(60);
        });

    private Dictionary<string, string?> BuildSettings() => new()
    {
        ["Mongo:ConnectionString"] = MongoConnectionString,
        ["Mongo:Database"] = MongoDatabaseName,
        ["RabbitMq:Host"] = RabbitMqHost,
        ["RabbitMq:Port"] = RabbitMqPort.ToString(),
        ["RabbitMq:VirtualHost"] = "/",
        ["RabbitMq:Username"] = RabbitMqUsername,
        ["RabbitMq:Password"] = RabbitMqPassword,
    };
}
