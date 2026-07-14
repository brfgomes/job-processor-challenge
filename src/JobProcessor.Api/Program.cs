using FluentValidation;
using JobProcessor.Api.Endpoints;
using JobProcessor.Application.UseCases;
using JobProcessor.Infrastructure;
using JobProcessor.Infrastructure.Messaging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using RabbitMQ.Client;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithThreadId()
    .Enrich.WithProperty("Application", "JobProcessor.Api")
    .MinimumLevel.Override("MassTransit", Serilog.Events.LogEventLevel.Warning)
    .WriteTo.Console());

builder.Services.AddMongoPersistence(builder.Configuration);
builder.Services.AddMessaging(builder.Configuration);

builder.Services.AddScoped<CreateJobUseCase>();
builder.Services.AddScoped<GetJobStatusUseCase>();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton(sp =>
{
    var options = sp.GetRequiredService<IOptions<RabbitMqOptions>>().Value;
    var factory = new ConnectionFactory
    {
        Uri = new Uri($"amqp://{options.Username}:{options.Password}@{options.Host}:{options.Port}{options.VirtualHost}"),
    };
    return factory.CreateConnectionAsync();
});

builder.Services.AddHealthChecks()
    .AddMongoDb(sp => sp.GetRequiredService<IMongoClient>(), name: "mongodb")
    .AddRabbitMQ(sp => sp.GetRequiredService<Task<IConnection>>(), name: "rabbitmq");

var app = builder.Build();

app.UseSerilogRequestLogging();

app.UseSwagger();
app.UseSwaggerUI();

app.MapJobEndpoints();
app.MapHealthChecks("/health");

app.Run();

// Exposes the implicit top-level-statements Program class to WebApplicationFactory<Program>
// in the integration tests; it is internal by default.
public partial class Program;
