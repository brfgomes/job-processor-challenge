using JobProcessor.Application.Abstractions;
using JobProcessor.Application.Dtos;
using JobProcessor.Domain;
using Microsoft.Extensions.Logging;

namespace JobProcessor.Application.UseCases;

public sealed class CreateJobUseCase(IJobRepository repository, IJobQueue queue, ILogger<CreateJobUseCase> logger)
{
    public async Task<JobResponse> ExecuteAsync(CreateJobRequest request, CancellationToken cancellationToken = default)
    {
        var job = Job.Create(request.Type, request.Payload.GetRawText());

        await repository.InsertAsync(job, cancellationToken);
        await queue.PublishJobCreatedAsync(job.Id, job.Type, cancellationToken);

        logger.LogInformation(
            "Job {JobId} of type {JobType} created",
            job.Id, job.Type);

        return JobResponse.FromDomain(job);
    }
}
