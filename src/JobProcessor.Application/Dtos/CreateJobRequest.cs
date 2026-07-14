using System.Text.Json;

namespace JobProcessor.Application.Dtos;

public sealed record CreateJobRequest(string Type, JsonElement Payload);
