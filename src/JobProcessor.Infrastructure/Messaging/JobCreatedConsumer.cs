using JobProcessor.Application.Abstractions;
using JobProcessor.Application.UseCases;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace JobProcessor.Infrastructure.Messaging;

public sealed class JobCreatedConsumer(ProcessJobUseCase processJob, ILogger<JobCreatedConsumer> logger)
    : IConsumer<JobCreated>
{
    public async Task Consume(ConsumeContext<JobCreated> context)
    {
        var result = await processJob.ExecuteAsync(context.Message.JobId, context.CancellationToken);

        logger.LogInformation(
            "Job {JobId} of type {JobType} processed with outcome {Outcome}",
            context.Message.JobId, context.Message.Type, result.Outcome);

        // Retry is an immediate re-publish of JobCreated. MassTransit's delayed redelivery
        // needs the RabbitMQ delayed-exchange plugin and scheduled redelivery needs an
        // external scheduler (Quartz) — both extra infra for a simulated workload. The
        // trade-off is no backoff between attempts, but the domain's MaxAttempts cap keeps
        // the loop bounded to a few quick retries.
        if (result.ShouldRequeue)
            await context.Publish(context.Message, context.CancellationToken);
    }
}
