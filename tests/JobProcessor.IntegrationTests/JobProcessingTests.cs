using System.Net.Http.Json;
using JobProcessor.Application.Dtos;
using JobProcessor.IntegrationTests.Fixtures;

namespace JobProcessor.IntegrationTests;

[Collection(JobProcessorCollection.Name)]
public sealed class JobProcessingTests(JobProcessorFixture fixture)
{
    private static readonly TimeSpan ProcessingTimeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(200);

    [Fact]
    public async Task CreatedJob_IsConsumedByWorker_AndCompletes()
    {
        await fixture.EnsureWorkerRunningAsync();

        var jobId = await PostJobAsync("SendEmail", """{"to":"user@example.com"}""");

        var job = await WaitUntilTerminalAsync(jobId);

        Assert.Equal("Completed", job.Status);
        Assert.Equal(0, job.Attempts);
        Assert.Null(job.LastError);
    }

    [Fact]
    public async Task FailingJob_IsRetriedUntilMaxAttempts_ThenFailsTerminally()
    {
        await fixture.EnsureWorkerRunningAsync();

        var jobId = await PostJobAsync("GenerateReport", """{"shouldFail":true}""");

        var job = await WaitUntilTerminalAsync(jobId);

        Assert.Equal("Failed", job.Status);
        Assert.Equal(job.MaxAttempts, job.Attempts);
        Assert.NotNull(job.LastError);
    }

    private async Task<Guid> PostJobAsync(string type, string payload)
    {
        var response = await fixture.ApiClient.PostAsJsonAsync("/jobs", new { type, payload });
        response.EnsureSuccessStatusCode();

        var created = await response.Content.ReadFromJsonAsync<JobResponse>();
        Assert.NotNull(created);

        return created.Id;
    }

    private async Task<JobResponse> WaitUntilTerminalAsync(Guid jobId)
    {
        var deadline = DateTime.UtcNow + ProcessingTimeout;
        JobResponse? last = null;

        while (DateTime.UtcNow < deadline)
        {
            var response = await fixture.ApiClient.GetAsync($"/jobs/{jobId}");
            response.EnsureSuccessStatusCode();

            last = await response.Content.ReadFromJsonAsync<JobResponse>();

            if (last is { Status: "Completed" or "Failed" })
                return last;

            await Task.Delay(PollInterval);
        }

        throw new TimeoutException(
            $"Job {jobId} did not reach a terminal status within {ProcessingTimeout.TotalSeconds:0}s " +
            $"(last status: {last?.Status ?? "unknown"}).");
    }
}
