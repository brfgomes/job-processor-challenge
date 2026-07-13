using JobProcessor.Domain;

namespace JobProcessor.Application.Abstractions;

public interface IJobRepository
{
    Task<Job?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task InsertAsync(Job job, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically claims a Pending job by transitioning it to Processing.
    /// Returns the claimed job, or null when the job does not exist or was
    /// already claimed by another worker (not Pending).
    /// </summary>
    Task<Job?> TryClaimAsync(Guid id, CancellationToken cancellationToken = default);

    Task UpdateAsync(Job job, CancellationToken cancellationToken = default);
}
