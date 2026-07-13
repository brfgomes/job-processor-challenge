using JobProcessor.Domain;

namespace JobProcessor.Application.Dtos;

public sealed record JobResponse(
    Guid Id,
    string Type,
    string Status,
    int Attempts,
    int MaxAttempts,
    string? LastError,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public static JobResponse FromDomain(Job job) => new(
        job.Id,
        job.Type,
        job.Status.ToString(),
        job.Attempts,
        job.MaxAttempts,
        job.LastError,
        job.CreatedAt,
        job.UpdatedAt);
}
