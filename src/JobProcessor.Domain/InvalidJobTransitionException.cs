namespace JobProcessor.Domain;

public sealed class InvalidJobTransitionException(JobStatus from, JobStatus to)
    : Exception($"Invalid job status transition from '{from}' to '{to}'.")
{
    public JobStatus From { get; } = from;

    public JobStatus To { get; } = to;
}
