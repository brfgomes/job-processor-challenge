using JobProcessor.Application.UseCases;
using JobProcessor.Infrastructure;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSerilog((services, configuration) => configuration
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithThreadId()
    .Enrich.WithProperty("Application", "JobProcessor.Worker")
    .MinimumLevel.Override("MassTransit", Serilog.Events.LogEventLevel.Warning)
    .WriteTo.Console());

builder.Services.AddMongoPersistence(builder.Configuration);
builder.Services.AddJobHandlers();
builder.Services.AddWorkerMessaging(builder.Configuration);
builder.Services.AddScoped<ProcessJobUseCase>();

builder.Build().Run();
