using JobProcessor.Application.Abstractions;
using JobProcessor.Domain;
using JobProcessor.Infrastructure;
using JobProcessor.Infrastructure.Handlers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace JobProcessor.UnitTests;

public class JobHandlersTests
{
    [Fact]
    public async Task SendEmailHandler_completes_for_regular_payload()
    {
        var handler = new SendEmailHandler(NullLogger<SendEmailHandler>.Instance);
        var job = Job.Create("SendEmail", """{"to":"user@example.com"}""");
        job.MarkAsProcessing();

        await handler.HandleAsync(job);
    }

    [Fact]
    public async Task SendEmailHandler_throws_when_payload_requests_failure()
    {
        var handler = new SendEmailHandler(NullLogger<SendEmailHandler>.Instance);
        var job = Job.Create("SendEmail", """{"shouldFail": true}""");
        job.MarkAsProcessing();

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(job));
    }

    [Fact]
    public async Task SendEmailHandler_completes_when_shouldFail_is_false()
    {
        var handler = new SendEmailHandler(NullLogger<SendEmailHandler>.Instance);
        var job = Job.Create("SendEmail", """{"shouldFail": false}""");
        job.MarkAsProcessing();

        await handler.HandleAsync(job);
    }

    [Fact]
    public async Task GenerateReportHandler_throws_when_payload_requests_failure()
    {
        var handler = new GenerateReportHandler(NullLogger<GenerateReportHandler>.Instance);
        var job = Job.Create("GenerateReport", """{"shouldFail": true}""");
        job.MarkAsProcessing();

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(job));
    }
}

public class JobHandlerFactoryTests
{
    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(Microsoft.Extensions.Logging.ILogger<>), typeof(NullLogger<>));
        services.AddJobHandlers();

        return services.BuildServiceProvider();
    }

    [Theory]
    [InlineData("SendEmail", typeof(SendEmailHandler))]
    [InlineData("GenerateReport", typeof(GenerateReportHandler))]
    public void Resolves_registered_handler_by_job_type(string jobType, Type expectedHandler)
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var factory = scope.ServiceProvider.GetRequiredService<IJobHandlerFactory>();

        var handler = factory.Resolve(jobType);

        Assert.IsType(expectedHandler, handler);
    }

    [Fact]
    public void Returns_null_for_unknown_job_type()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var factory = scope.ServiceProvider.GetRequiredService<IJobHandlerFactory>();

        Assert.Null(factory.Resolve("UnknownType"));
    }
}
