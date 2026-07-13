using JobProcessor.Domain;

namespace JobProcessor.Application.Abstractions;

public interface IJobHandler
{
    string JobType { get; }

    Task HandleAsync(Job job, CancellationToken cancellationToken = default);
}
