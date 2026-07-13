using JobProcessor.Application.Abstractions;
using MassTransit;

namespace JobProcessor.Infrastructure.Messaging;

public class MassTransitJobQueue(IPublishEndpoint publishEndpoint) : IJobQueue
{
    public Task PublishJobCreatedAsync(Guid jobId, string type, CancellationToken cancellationToken = default) =>
        publishEndpoint.Publish(new JobCreated(jobId, type), cancellationToken);
}
