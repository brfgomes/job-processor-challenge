using JobProcessor.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace JobProcessor.Infrastructure.Messaging;

// Placeholder until MassTransit/RabbitMQ publishing is added in the next stage.
// Jobs are persisted as Pending and picked up once a real queue triggers processing.
public class NoOpJobQueue(ILogger<NoOpJobQueue> logger) : IJobQueue
{
    public Task PublishJobCreatedAsync(Guid jobId, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("NoOpJobQueue: skipped publish for job {JobId}", jobId);
        return Task.CompletedTask;
    }
}
