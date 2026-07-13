using JobProcessor.Application.Abstractions;
using JobProcessor.Application.Dtos;
using JobProcessor.Domain;

namespace JobProcessor.Application.UseCases;

public sealed class ProcessJobUseCase(IJobRepository repository, IJobHandlerFactory handlerFactory)
{
    public async Task<ProcessJobResult> ExecuteAsync(Guid jobId, CancellationToken cancellationToken = default)
    {
        var job = await repository.TryClaimAsync(jobId, cancellationToken);

        if (job is null)
            return new ProcessJobResult(ProcessJobOutcome.Skipped);

        var handler = handlerFactory.Resolve(job.Type);

        if (handler is null)
        {
            // Retrying would never succeed, so the retry budget does not apply.
            job.MarkAsFailedPermanently($"No handler registered for job type '{job.Type}'.");
            await repository.UpdateAsync(job, cancellationToken);

            return new ProcessJobResult(ProcessJobOutcome.Failed);
        }

        try
        {
            await handler.HandleAsync(job, cancellationToken);
            job.MarkAsCompleted();
            await repository.UpdateAsync(job, cancellationToken);

            return new ProcessJobResult(ProcessJobOutcome.Completed);
        }
        catch (Exception ex)
        {
            job.MarkAsFailed(ex.Message);
            await repository.UpdateAsync(job, cancellationToken);

            return new ProcessJobResult(job.Status == JobStatus.Pending
                ? ProcessJobOutcome.Retrying
                : ProcessJobOutcome.Failed);
        }
    }
}
