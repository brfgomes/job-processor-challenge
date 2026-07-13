namespace JobProcessor.Application.Dtos;

public sealed record CreateJobRequest(string Type, string Payload);
