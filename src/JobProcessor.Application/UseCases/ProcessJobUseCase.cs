using JobProcessor.Application.Abstractions;
using JobProcessor.Application.Dtos;
using JobProcessor.Domain;
using Microsoft.Extensions.Logging;

namespace JobProcessor.Application.UseCases;

public sealed class ProcessJobUseCase(
    IJobRepository repository,
    IJobHandlerFactory handlerFactory,
    ILogger<ProcessJobUseCase> logger)
{
    public async Task<ProcessJobResult> ExecuteAsync(Guid jobId, CancellationToken cancellationToken = default)
    {
        var job = await repository.TryClaimAsync(jobId, cancellationToken);

        if (job is null)
        {
            logger.LogInformation("Job {JobId} claim skipped, already claimed or not pending", jobId);
            return new ProcessJobResult(ProcessJobOutcome.Skipped);
        }

        logger.LogInformation(
            "Job {JobId} of type {JobType} claimed, attempt {Attempt} of {MaxAttempts}",
            job.Id, job.Type, job.Attempts + 1, job.MaxAttempts);

        var handler = handlerFactory.Resolve(job.Type);

        if (handler is null)
        {
            // Retrying would never succeed, so the retry budget does not apply.
            job.MarkAsFailedPermanently($"No handler registered for job type '{job.Type}'.");
            await repository.UpdateAsync(job, cancellationToken);

            logger.LogWarning(
                "Job {JobId} of type {JobType} failed terminally at attempt {Attempt}: no handler registered",
                job.Id, job.Type, job.Attempts);

            return new ProcessJobResult(ProcessJobOutcome.Failed);
        }

        try
        {
            await handler.HandleAsync(job, cancellationToken);
            job.MarkAsCompleted();
            await repository.UpdateAsync(job, cancellationToken);

            logger.LogInformation(
                "Job {JobId} of type {JobType} completed successfully at attempt {Attempt}",
                job.Id, job.Type, job.Attempts);

            return new ProcessJobResult(ProcessJobOutcome.Completed);
        }
        catch (Exception ex)
        {
            job.MarkAsFailed(ex.Message);
            await repository.UpdateAsync(job, cancellationToken);

            if (job.Status == JobStatus.Pending)
            {
                logger.LogWarning(
                    "Job {JobId} of type {JobType} failed attempt {Attempt} of {MaxAttempts}, retry scheduled",
                    job.Id, job.Type, job.Attempts, job.MaxAttempts);

                return new ProcessJobResult(ProcessJobOutcome.Retrying);
            }

            logger.LogWarning(
                "Job {JobId} of type {JobType} failed terminally at attempt {Attempt} of {MaxAttempts}",
                job.Id, job.Type, job.Attempts, job.MaxAttempts);

            return new ProcessJobResult(ProcessJobOutcome.Failed);
        }
    }
}
