using JobProcessor.Application.Dtos;
using JobProcessor.Application.UseCases;
using JobProcessor.Domain;
using Microsoft.Extensions.Logging.Abstractions;

namespace JobProcessor.UnitTests;

public class ProcessJobUseCaseTests
{
    private readonly FakeJobRepository _repository = new();

    private static Job CreateStoredJob(int maxAttempts = Job.DefaultMaxAttempts) =>
        Job.Create("SendEmail", """{"to":"user@example.com"}""", maxAttempts);

    private ProcessJobUseCase CreateUseCase(params FakeJobHandler[] handlers) =>
        new(_repository, new FakeJobHandlerFactory(handlers), NullLogger<ProcessJobUseCase>.Instance);

    [Fact]
    public async Task ExecuteAsync_WhenClaimFails_ReturnsSkippedWithoutResolvingHandler()
    {
        var factory = new FakeJobHandlerFactory();
        var useCase = new ProcessJobUseCase(_repository, factory, NullLogger<ProcessJobUseCase>.Instance);

        var result = await useCase.ExecuteAsync(Guid.NewGuid());

        Assert.Equal(ProcessJobOutcome.Skipped, result.Outcome);
        Assert.False(result.ShouldRequeue);
        Assert.Empty(factory.ResolvedTypes);
        Assert.Empty(_repository.Updated);
    }

    [Fact]
    public async Task ExecuteAsync_WhenJobIsAlreadyCompleted_ReturnsSkipped()
    {
        var job = CreateStoredJob();
        job.MarkAsProcessing();
        job.MarkAsCompleted();
        _repository.StoredJob = job;

        var result = await CreateUseCase().ExecuteAsync(job.Id);

        Assert.Equal(ProcessJobOutcome.Skipped, result.Outcome);
    }

    [Fact]
    public async Task ExecuteAsync_WithUnknownJobType_MarksJobAsPermanentlyFailed()
    {
        var job = CreateStoredJob();
        _repository.StoredJob = job;

        var result = await CreateUseCase().ExecuteAsync(job.Id);

        Assert.Equal(ProcessJobOutcome.Failed, result.Outcome);
        Assert.False(result.ShouldRequeue);
        Assert.Equal(JobStatus.Failed, job.Status);
        Assert.Contains("SendEmail", job.LastError);
        Assert.Same(job, Assert.Single(_repository.Updated));
    }

    [Fact]
    public async Task ExecuteAsync_WhenHandlerSucceeds_MarksJobAsCompleted()
    {
        var job = CreateStoredJob();
        _repository.StoredJob = job;
        var handler = new FakeJobHandler("SendEmail");

        var result = await CreateUseCase(handler).ExecuteAsync(job.Id);

        Assert.Equal(ProcessJobOutcome.Completed, result.Outcome);
        Assert.False(result.ShouldRequeue);
        Assert.Equal(JobStatus.Completed, job.Status);
        Assert.Same(job, Assert.Single(handler.HandledJobs));
        Assert.Same(job, Assert.Single(_repository.Updated));
    }

    [Fact]
    public async Task ExecuteAsync_WhenHandlerFailsWithAttemptsRemaining_ReturnsRetrying()
    {
        var job = CreateStoredJob(maxAttempts: 3);
        _repository.StoredJob = job;
        var handler = new FakeJobHandler("SendEmail", new InvalidOperationException("smtp timeout"));

        var result = await CreateUseCase(handler).ExecuteAsync(job.Id);

        Assert.Equal(ProcessJobOutcome.Retrying, result.Outcome);
        Assert.True(result.ShouldRequeue);
        Assert.Equal(JobStatus.Pending, job.Status);
        Assert.Equal(1, job.Attempts);
        Assert.Equal("smtp timeout", job.LastError);
        Assert.Same(job, Assert.Single(_repository.Updated));
    }

    [Fact]
    public async Task ExecuteAsync_WhenHandlerFailsOnLastAttempt_ReturnsFailed()
    {
        var job = CreateStoredJob(maxAttempts: 1);
        _repository.StoredJob = job;
        var handler = new FakeJobHandler("SendEmail", new InvalidOperationException("smtp timeout"));

        var result = await CreateUseCase(handler).ExecuteAsync(job.Id);

        Assert.Equal(ProcessJobOutcome.Failed, result.Outcome);
        Assert.False(result.ShouldRequeue);
        Assert.Equal(JobStatus.Failed, job.Status);
        Assert.Equal(1, job.Attempts);
        Assert.Equal("smtp timeout", job.LastError);
        Assert.Same(job, Assert.Single(_repository.Updated));
    }
}
