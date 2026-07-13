using FluentValidation;
using JobProcessor.Application.Dtos;
using JobProcessor.Application.UseCases;

namespace JobProcessor.Api.Endpoints;

public static class JobEndpoints
{
    public static IEndpointRouteBuilder MapJobEndpoints(this IEndpointRouteBuilder app)
    {
        var jobs = app.MapGroup("/jobs");

        jobs.MapPost("/", async (
            CreateJobRequest request,
            IValidator<CreateJobRequest> validator,
            CreateJobUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
                return Results.ValidationProblem(validationResult.ToDictionary());

            var response = await useCase.ExecuteAsync(request, cancellationToken);
            return Results.Created($"/jobs/{response.Id}", response);
        });

        jobs.MapGet("/{id:guid}", async (
            Guid id,
            GetJobStatusUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var response = await useCase.ExecuteAsync(id, cancellationToken);
            return response is null ? Results.NotFound() : Results.Ok(response);
        });

        return app;
    }
}
