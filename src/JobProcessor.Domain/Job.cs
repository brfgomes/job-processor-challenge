namespace JobProcessor.Domain;

public class Job
{
    public const int DefaultMaxAttempts = 3;

    private static readonly IReadOnlyDictionary<JobStatus, JobStatus[]> AllowedTransitions =
        new Dictionary<JobStatus, JobStatus[]>
        {
            [JobStatus.Pending] = [JobStatus.Processing], // Processing -> Pending is the retry path
            [JobStatus.Processing] = [JobStatus.Completed, JobStatus.Failed, JobStatus.Pending],
            [JobStatus.Completed] = [],
            [JobStatus.Failed] = []
        };

    private Job(Guid id, string type, string payload, int maxAttempts, DateTime createdAt)
    {
        Id = id;
        Type = type;
        Payload = payload;
        Status = JobStatus.Pending;
        Attempts = 0;
        MaxAttempts = maxAttempts;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string Type { get; private set; }

    public string Payload { get; private set; }

    public JobStatus Status { get; private set; }

    public int Attempts { get; private set; }

    public int MaxAttempts { get; private set; }

    public string? LastError { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public static Job Create(string type, string payload, int maxAttempts = DefaultMaxAttempts)
    {
        if (string.IsNullOrWhiteSpace(type))
            throw new ArgumentException("Job type must not be empty.", nameof(type));

        if (string.IsNullOrWhiteSpace(payload))
            throw new ArgumentException("Job payload must not be empty.", nameof(payload));

        if (maxAttempts < 1)
            throw new ArgumentOutOfRangeException(nameof(maxAttempts), maxAttempts, "Max attempts must be at least 1.");

        return new Job(Guid.NewGuid(), type, payload, maxAttempts, DateTime.UtcNow);
    }

    public void MarkAsProcessing() => TransitionTo(JobStatus.Processing);

    public void MarkAsCompleted() => TransitionTo(JobStatus.Completed);

    public void MarkAsFailed(string error)
    {
        var target = Attempts + 1 < MaxAttempts ? JobStatus.Pending : JobStatus.Failed;

        TransitionTo(target);

        Attempts++;
        LastError = error;
    }

    // For errors that no retry can fix (e.g. unknown job type): goes straight to Failed
    // without touching Attempts, since no execution attempt actually happened.
    public void MarkAsFailedPermanently(string error)
    {
        TransitionTo(JobStatus.Failed);

        LastError = error;
    }

    private void TransitionTo(JobStatus target)
    {
        if (!AllowedTransitions[Status].Contains(target))
            throw new InvalidJobTransitionException(Status, target);

        Status = target;
        UpdatedAt = DateTime.UtcNow;
    }
}
