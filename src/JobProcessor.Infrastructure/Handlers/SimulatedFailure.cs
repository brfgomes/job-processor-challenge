using System.Text.Json;
using JobProcessor.Domain;

namespace JobProcessor.Infrastructure.Handlers;

internal static class SimulatedFailure
{
    // Test hook for the retry flow: a payload with "shouldFail": true makes the handler
    // throw, exercising MarkAsFailed / re-publish without any real failing dependency.
    public static void ThrowIfRequested(Job job)
    {
        using var payload = JsonDocument.Parse(job.Payload);

        if (payload.RootElement.ValueKind == JsonValueKind.Object &&
            payload.RootElement.TryGetProperty("shouldFail", out var flag) &&
            flag.ValueKind == JsonValueKind.True)
        {
            throw new InvalidOperationException("Simulated failure requested by payload.");
        }
    }
}
