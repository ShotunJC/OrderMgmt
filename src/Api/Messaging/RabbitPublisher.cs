using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;
using RMQ = RabbitMQ.Client;

namespace Api.Messaging;

public interface IEventPublisher
{
    Task PublishAsync<T>(string exchange, string routingKey, T message, CancellationToken ct);
}

public sealed class RabbitPublisher : IEventPublisher
{
    private readonly RMQ.ConnectionFactory _factory;

    public RabbitPublisher(IConfiguration cfg)
    {
        _factory = new RMQ.ConnectionFactory
        {
            HostName = cfg["Rabbit:Host"] ?? "localhost",
            Port = int.TryParse(cfg["Rabbit:Port"], out var p) ? p : 5672,
            UserName = cfg["Rabbit:User"] ?? "guest",
            Password = cfg["Rabbit:Pass"] ?? "guest"
        };

        // This property is not needed for publishing; only for async consumers.
        // If you had it, remove it:
        // DispatchConsumersAsync = true
    }

    public async Task PublishAsync<T>(string exchange, string routingKey, T message, CancellationToken ct)
    {
        await using var conn = await _factory.CreateConnectionAsync(ct);
        await using var ch = await conn.CreateChannelAsync();

        await ch.ExchangeDeclareAsync(exchange: exchange, type: RMQ.ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: ct);

        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        var props = new RMQ.BasicProperties { Persistent = true };

        await ch.BasicPublishAsync(
            exchange: exchange,
            routingKey: routingKey,
            mandatory: false,
            basicProperties: props,
            body: body,
            cancellationToken: ct
        );
    }

   

}
