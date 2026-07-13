using JobProcessor.Domain;

namespace JobProcessor.UnitTests;

public class JobTests
{
    private static Job CreateJob(int maxAttempts = Job.DefaultMaxAttempts) =>
        Job.Create("SendEmail", """{"to":"user@example.com"}""", maxAttempts);

    [Fact]
    public void Create_WithValidArguments_ReturnsPendingJob()
    {
        var before = DateTime.UtcNow;

        var job = Job.Create("SendEmail", """{"to":"user@example.com"}""");

        Assert.NotEqual(Guid.Empty, job.Id);
        Assert.Equal("SendEmail", job.Type);
        Assert.Equal("""{"to":"user@example.com"}""", job.Payload);
        Assert.Equal(JobStatus.Pending, job.Status);
        Assert.Equal(0, job.Attempts);
        Assert.Equal(3, job.MaxAttempts);
        Assert.Null(job.LastError);
        Assert.InRange(job.CreatedAt, before, DateTime.UtcNow);
        Assert.Equal(job.CreatedAt, job.UpdatedAt);
    }

    [Fact]
    public void Create_WithCustomMaxAttempts_SetsMaxAttempts()
    {
        var job = CreateJob(maxAttempts: 5);

        Assert.Equal(5, job.MaxAttempts);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidType_ThrowsArgumentException(string? type)
    {
        Assert.Throws<ArgumentException>(() => Job.Create(type!, """{"to":"user@example.com"}"""));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidPayload_ThrowsArgumentException(string? payload)
    {
        Assert.Throws<ArgumentException>(() => Job.Create("SendEmail", payload!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithNonPositiveMaxAttempts_ThrowsArgumentOutOfRangeException(int maxAttempts)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreateJob(maxAttempts));
    }

    [Fact]
    public void MarkAsProcessing_FromPending_TransitionsToProcessing()
    {
        var job = CreateJob();

        job.MarkAsProcessing();

        Assert.Equal(JobStatus.Processing, job.Status);
    }

    [Fact]
    public void MarkAsCompleted_FromProcessing_TransitionsToCompleted()
    {
        var job = CreateJob();
        job.MarkAsProcessing();

        job.MarkAsCompleted();

        Assert.Equal(JobStatus.Completed, job.Status);
    }

    [Fact]
    public void MarkAsFailed_FromProcessingWithAttemptsBelowMax_TransitionsBackToPending()
    {
        var job = CreateJob(maxAttempts: 3);
        job.MarkAsProcessing();

        job.MarkAsFailed("smtp timeout");

        Assert.Equal(JobStatus.Pending, job.Status);
        Assert.Equal(1, job.Attempts);
        Assert.Equal("smtp timeout", job.LastError);
    }

    [Fact]
    public void MarkAsFailed_WhenAttemptsReachMax_TransitionsToFailed()
    {
        var job = CreateJob(maxAttempts: 1);
        job.MarkAsProcessing();

        job.MarkAsFailed("smtp timeout");

        Assert.Equal(JobStatus.Failed, job.Status);
        Assert.Equal(1, job.Attempts);
        Assert.Equal("smtp timeout", job.LastError);
    }

    [Fact]
    public void MarkAsFailed_ExhaustingAllRetries_EndsFailedWithAttemptsAtMax()
    {
        var job = CreateJob(maxAttempts: 3);

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            job.MarkAsProcessing();
            job.MarkAsFailed($"error {attempt}");
            Assert.Equal(JobStatus.Pending, job.Status);
            Assert.Equal(attempt, job.Attempts);
        }

        job.MarkAsProcessing();
        job.MarkAsFailed("error 3");

        Assert.Equal(JobStatus.Failed, job.Status);
        Assert.Equal(3, job.Attempts);
        Assert.Equal("error 3", job.LastError);
    }

    [Fact]
    public void MarkAsFailedPermanently_FromProcessing_TransitionsToFailedWithoutConsumingAttempts()
    {
        var job = CreateJob(maxAttempts: 3);
        job.MarkAsProcessing();

        job.MarkAsFailedPermanently("unknown job type");

        Assert.Equal(JobStatus.Failed, job.Status);
        Assert.Equal(0, job.Attempts);
        Assert.Equal("unknown job type", job.LastError);
    }

    [Fact]
    public void MarkAsFailedPermanently_FromPending_Throws()
    {
        var job = CreateJob();

        Assert.Throws<InvalidJobTransitionException>(() => job.MarkAsFailedPermanently("boom"));
    }

    [Fact]
    public void MarkAsProcessing_FromProcessing_Throws()
    {
        var job = CreateJob();
        job.MarkAsProcessing();

        var exception = Assert.Throws<InvalidJobTransitionException>(job.MarkAsProcessing);

        Assert.Equal(JobStatus.Processing, exception.From);
        Assert.Equal(JobStatus.Processing, exception.To);
    }

    [Fact]
    public void MarkAsCompleted_FromPending_Throws()
    {
        var job = CreateJob();

        Assert.Throws<InvalidJobTransitionException>(job.MarkAsCompleted);
    }

    [Fact]
    public void MarkAsFailed_FromPending_ThrowsAndLeavesJobUntouched()
    {
        var job = CreateJob();

        Assert.Throws<InvalidJobTransitionException>(() => job.MarkAsFailed("boom"));

        Assert.Equal(JobStatus.Pending, job.Status);
        Assert.Equal(0, job.Attempts);
        Assert.Null(job.LastError);
    }

    [Fact]
    public void Completed_IsTerminal()
    {
        var job = CreateJob();
        job.MarkAsProcessing();
        job.MarkAsCompleted();

        Assert.Throws<InvalidJobTransitionException>(job.MarkAsProcessing);
        Assert.Throws<InvalidJobTransitionException>(job.MarkAsCompleted);
        Assert.Throws<InvalidJobTransitionException>(() => job.MarkAsFailed("boom"));
    }

    [Fact]
    public void Failed_IsTerminal()
    {
        var job = CreateJob(maxAttempts: 1);
        job.MarkAsProcessing();
        job.MarkAsFailed("boom");

        Assert.Throws<InvalidJobTransitionException>(job.MarkAsProcessing);
        Assert.Throws<InvalidJobTransitionException>(job.MarkAsCompleted);
        Assert.Throws<InvalidJobTransitionException>(() => job.MarkAsFailed("boom"));
    }
}
