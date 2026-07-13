using JobProcessor.Application.UseCases;
using JobProcessor.Domain;

namespace JobProcessor.UnitTests;

public class GetJobStatusUseCaseTests
{
    private readonly FakeJobRepository _repository = new();
    private readonly GetJobStatusUseCase _useCase;

    public GetJobStatusUseCaseTests()
    {
        _useCase = new GetJobStatusUseCase(_repository);
    }

    [Fact]
    public async Task ExecuteAsync_WhenJobExists_ReturnsResponse()
    {
        var job = Job.Create("SendEmail", """{"to":"user@example.com"}""");
        _repository.StoredJob = job;

        var response = await _useCase.ExecuteAsync(job.Id);

        Assert.NotNull(response);
        Assert.Equal(job.Id, response.Id);
        Assert.Equal(job.Type, response.Type);
        Assert.Equal(nameof(JobStatus.Pending), response.Status);
    }

    [Fact]
    public async Task ExecuteAsync_WhenJobDoesNotExist_ReturnsNull()
    {
        var response = await _useCase.ExecuteAsync(Guid.NewGuid());

        Assert.Null(response);
    }
}
