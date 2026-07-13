namespace JobProcessor.Application.Dtos;

public sealed record ProcessJobResult(ProcessJobOutcome Outcome)
{
    public bool ShouldRequeue => Outcome == ProcessJobOutcome.Retrying;
}
