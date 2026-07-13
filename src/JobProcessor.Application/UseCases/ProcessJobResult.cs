namespace JobProcessor.Application.UseCases;

public enum ProcessJobOutcome
{
    /// <summary>Job was not Pending (already claimed, finished, or unknown id); nothing to do.</summary>
    Skipped,
    Completed,
    /// <summary>Handler failed but the job went back to Pending; the caller must requeue it.</summary>
    Retrying,
    Failed
}

public sealed record ProcessJobResult(ProcessJobOutcome Outcome)
{
    public bool ShouldRequeue => Outcome == ProcessJobOutcome.Retrying;
}
