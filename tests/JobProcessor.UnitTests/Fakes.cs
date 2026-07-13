using JobProcessor.Application.Abstractions;
using JobProcessor.Domain;

namespace JobProcessor.UnitTests;

public sealed class FakeJobRepository : IJobRepository
{
    public List<Job> Inserted { get; } = [];

    public List<Job> Updated { get; } = [];

    public Job? StoredJob { get; set; }

    public Task<Job?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(StoredJob?.Id == id ? StoredJob : null);

    public Task InsertAsync(Job job, CancellationToken cancellationToken = default)
    {
        Inserted.Add(job);
        return Task.CompletedTask;
    }

    public Task<Job?> TryClaimAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (StoredJob is null || StoredJob.Id != id || StoredJob.Status != JobStatus.Pending)
            return Task.FromResult<Job?>(null);

        StoredJob.MarkAsProcessing();
        return Task.FromResult<Job?>(StoredJob);
    }

    public Task UpdateAsync(Job job, CancellationToken cancellationToken = default)
    {
        Updated.Add(job);
        return Task.CompletedTask;
    }
}

public sealed class FakeJobQueue : IJobQueue
{
    public List<Guid> PublishedJobIds { get; } = [];

    public Task PublishJobCreatedAsync(Guid jobId, string type, CancellationToken cancellationToken = default)
    {
        PublishedJobIds.Add(jobId);
        return Task.CompletedTask;
    }
}

public sealed class FakeJobHandler(string jobType, Exception? failure = null) : IJobHandler
{
    public string JobType { get; } = jobType;

    public List<Job> HandledJobs { get; } = [];

    public Task HandleAsync(Job job, CancellationToken cancellationToken = default)
    {
        HandledJobs.Add(job);
        return failure is null ? Task.CompletedTask : Task.FromException(failure);
    }
}

public sealed class FakeJobHandlerFactory(params IJobHandler[] handlers) : IJobHandlerFactory
{
    public List<string> ResolvedTypes { get; } = [];

    public IJobHandler? Resolve(string jobType)
    {
        ResolvedTypes.Add(jobType);
        return handlers.FirstOrDefault(handler => handler.JobType == jobType);
    }
}
