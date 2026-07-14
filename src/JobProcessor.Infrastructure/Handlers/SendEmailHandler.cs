using JobProcessor.Application.Abstractions;
using JobProcessor.Domain;
using Microsoft.Extensions.Logging;

namespace JobProcessor.Infrastructure.Handlers;

public sealed class SendEmailHandler(ILogger<SendEmailHandler> logger) : IJobHandler
{
    public const string HandledJobType = "SendEmail";

    public string JobType => HandledJobType;

    public async Task HandleAsync(Job job, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Sending email for job {JobId} ({JobType}), attempt {Attempt} of {MaxAttempts}",
            job.Id, job.Type, job.Attempts + 1, job.MaxAttempts);

        SimulatedFailure.ThrowIfRequested(job);

        await Task.Delay(TimeSpan.FromMilliseconds(200), cancellationToken);

        logger.LogInformation("Email sent for job {JobId}", job.Id);
    }
}
