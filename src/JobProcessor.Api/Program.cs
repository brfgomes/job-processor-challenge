using FluentValidation;
using JobProcessor.Api.Endpoints;
using JobProcessor.Application.UseCases;
using JobProcessor.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMongoPersistence(builder.Configuration);
builder.Services.AddNoOpJobQueue();

builder.Services.AddScoped<CreateJobUseCase>();
builder.Services.AddScoped<GetJobStatusUseCase>();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapJobEndpoints();

app.Run();
