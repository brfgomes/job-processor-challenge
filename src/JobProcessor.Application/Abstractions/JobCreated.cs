namespace JobProcessor.Application.Abstractions;

public sealed record JobCreated(Guid JobId, string Type);
