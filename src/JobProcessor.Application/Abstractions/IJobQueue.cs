namespace JobProcessor.Application.Abstractions;

public interface IJobQueue
{
    Task PublishJobCreatedAsync(Guid jobId, CancellationToken cancellationToken = default);
}
