using System.Text.Json;
using JobProcessor.Application.Dtos;
using JobProcessor.Application.UseCases;
using JobProcessor.Domain;
using Microsoft.Extensions.Logging.Abstractions;

namespace JobProcessor.UnitTests;

public class CreateJobUseCaseTests
{
    private readonly FakeJobRepository _repository = new();
    private readonly FakeJobQueue _queue = new();
    private readonly CreateJobUseCase _useCase;

    public CreateJobUseCaseTests()
    {
        _useCase = new CreateJobUseCase(_repository, _queue, NullLogger<CreateJobUseCase>.Instance);
    }

    private static JsonElement CreatePayload() =>
        JsonDocument.Parse("""{"to":"user@example.com"}""").RootElement;

    [Fact]
    public async Task ExecuteAsync_WithValidRequest_PersistsAndPublishesAndReturnsResponse()
    {
        var request = new CreateJobRequest("SendEmail", CreatePayload());

        var response = await _useCase.ExecuteAsync(request);

        var inserted = Assert.Single(_repository.Inserted);
        Assert.Equal(inserted.Id, Assert.Single(_queue.PublishedJobIds));

        Assert.Equal(inserted.Id, response.Id);
        Assert.Equal("SendEmail", response.Type);
        Assert.Equal(nameof(JobStatus.Pending), response.Status);
        Assert.Equal(0, response.Attempts);
        Assert.Equal(Job.DefaultMaxAttempts, response.MaxAttempts);
        Assert.Null(response.LastError);
        Assert.Equal(inserted.CreatedAt, response.CreatedAt);
        Assert.Equal(inserted.UpdatedAt, response.UpdatedAt);
    }

    [Fact]
    public async Task ExecuteAsync_PersistsBeforePublishing()
    {
        var request = new CreateJobRequest("SendEmail", CreatePayload());

        await _useCase.ExecuteAsync(request);

        var inserted = Assert.Single(_repository.Inserted);
        Assert.Equal(JobStatus.Pending, inserted.Status);
    }

    [Fact]
    public async Task ExecuteAsync_WithInvalidType_ThrowsAndDoesNotPersistOrPublish()
    {
        var request = new CreateJobRequest("", CreatePayload());

        await Assert.ThrowsAsync<ArgumentException>(() => _useCase.ExecuteAsync(request));

        Assert.Empty(_repository.Inserted);
        Assert.Empty(_queue.PublishedJobIds);
    }
}
