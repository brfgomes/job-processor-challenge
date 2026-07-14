using JobProcessor.Application.Abstractions;
using JobProcessor.Domain;
using Microsoft.Extensions.Logging;

namespace JobProcessor.Infrastructure.Handlers;

public sealed class GenerateReportHandler(ILogger<GenerateReportHandler> logger) : IJobHandler
{
    public const string HandledJobType = "GenerateReport";

    public string JobType => HandledJobType;

    public async Task HandleAsync(Job job, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Generating report for job {JobId} ({JobType}), attempt {Attempt} of {MaxAttempts}",
            job.Id, job.Type, job.Attempts + 1, job.MaxAttempts);

        SimulatedFailure.ThrowIfRequested(job);

        await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);

        logger.LogInformation("Report generated for job {JobId}", job.Id);
    }
}
