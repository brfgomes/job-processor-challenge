using JobProcessor.Application.UseCases;
using JobProcessor.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddMongoPersistence(builder.Configuration);
builder.Services.AddJobHandlers();
builder.Services.AddWorkerMessaging(builder.Configuration);
builder.Services.AddScoped<ProcessJobUseCase>();

builder.Build().Run();
