namespace JobProcessor.Application.Abstractions;

public interface IJobQueue
{
    Task PublishJobCreatedAsync(Guid jobId, string type, CancellationToken cancellationToken = default);
}
