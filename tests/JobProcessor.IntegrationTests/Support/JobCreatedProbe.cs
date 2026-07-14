using System.Text.Json;
using RabbitMQ.Client;

namespace JobProcessor.IntegrationTests.Support;

/// <summary>
/// Binds an exclusive server-named queue to the JobCreated publish exchange so a test
/// can observe what the API publishes without touching the worker's own queue.
/// </summary>
internal sealed class JobCreatedProbe : IAsyncDisposable
{
    // MassTransit names the publish exchange after the message type's full name.
    private const string JobCreatedExchange = "JobProcessor.Application.Abstractions:JobCreated";

    private readonly IConnection _connection;
    private readonly IChannel _channel;
    private readonly string _queueName;

    private JobCreatedProbe(IConnection connection, IChannel channel, string queueName)
    {
        _connection = connection;
        _channel = channel;
        _queueName = queueName;
    }

    public static async Task<JobCreatedProbe> BindAsync(string host, int port, string username, string password)
    {
        var factory = new ConnectionFactory
        {
            HostName = host,
            Port = port,
            UserName = username,
            Password = password,
        };

        var connection = await factory.CreateConnectionAsync();
        var channel = await connection.CreateChannelAsync();

        // Same declaration MassTransit uses for its publish topology, so whichever
        // side declares first the other one is a no-op instead of a channel error.
        await channel.ExchangeDeclareAsync(JobCreatedExchange, ExchangeType.Fanout, durable: true, autoDelete: false);

        var queue = await channel.QueueDeclareAsync();
        await channel.QueueBindAsync(queue.QueueName, JobCreatedExchange, routingKey: string.Empty);

        return new JobCreatedProbe(connection, channel, queue.QueueName);
    }

    public async Task<(Guid JobId, string Type)> WaitForJobCreatedAsync(TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;

        while (DateTime.UtcNow < deadline)
        {
            var delivery = await _channel.BasicGetAsync(_queueName, autoAck: true);

            if (delivery is not null)
            {
                using var envelope = JsonDocument.Parse(delivery.Body);
                var message = envelope.RootElement.GetProperty("message");

                return (message.GetProperty("jobId").GetGuid(), message.GetProperty("type").GetString()!);
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }

        throw new TimeoutException($"No JobCreated message arrived within {timeout.TotalSeconds:0}s.");
    }

    public async ValueTask DisposeAsync()
    {
        await _channel.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
