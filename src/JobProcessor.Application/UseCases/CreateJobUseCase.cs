using JobProcessor.Application.Abstractions;
using JobProcessor.Application.Dtos;
using JobProcessor.Domain;

namespace JobProcessor.Application.UseCases;

public sealed class CreateJobUseCase(IJobRepository repository, IJobQueue queue)
{
    public async Task<JobResponse> ExecuteAsync(CreateJobRequest request, CancellationToken cancellationToken = default)
    {
        var job = Job.Create(request.Type, request.Payload);

        await repository.InsertAsync(job, cancellationToken);
        await queue.PublishJobCreatedAsync(job.Id, job.Type, cancellationToken);

        return JobResponse.FromDomain(job);
    }
}
