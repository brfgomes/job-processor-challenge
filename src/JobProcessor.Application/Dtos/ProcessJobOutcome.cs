namespace JobProcessor.Application.Dtos;

public enum ProcessJobOutcome
{
    /// <summary>Job was not Pending (already claimed, finished, or unknown id); nothing to do.</summary>
    Skipped,
    Completed,
    /// <summary>Handler failed but the job went back to Pending; the caller must requeue it.</summary>
    Retrying,
    Failed
}
