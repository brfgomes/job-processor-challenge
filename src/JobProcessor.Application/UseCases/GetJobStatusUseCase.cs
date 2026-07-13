using JobProcessor.Application.Abstractions;
using JobProcessor.Application.Dtos;

namespace JobProcessor.Application.UseCases;

public sealed class GetJobStatusUseCase(IJobRepository repository)
{
    public async Task<JobResponse?> ExecuteAsync(Guid jobId, CancellationToken cancellationToken = default)
    {
        var job = await repository.GetByIdAsync(jobId, cancellationToken);

        return job is null ? null : JobResponse.FromDomain(job);
    }
}
