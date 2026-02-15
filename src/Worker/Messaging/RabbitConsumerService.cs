using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Worker.Data;

namespace Worker.Messaging;

public sealed class RabbitConsumerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private IConnection? _connection;
    private IModel? _channel;

    private const string Exchange = "order.events";

    private const string Queue = "order.created.q";
    private const string RetryQueue = "order.created.q.retry";
    private const string DlqQueue = "order.created.q.dlq";

    private const string RoutingKey = "order.created";
    private const int RetryDelayMs = 10_000;
    private const int MaxRetries = 5;


    public RabbitConsumerService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var host = Environment.GetEnvironmentVariable("Rabbit__Host") ?? "localhost";

        var factory = new ConnectionFactory
        {
            HostName = host,
            DispatchConsumersAsync = true
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare(Exchange, ExchangeType.Topic, durable: true, autoDelete: false);

        // Main queue: failures dead-letter to retry queue
        var mainArgs = new Dictionary<string, object>
        {
            ["x-dead-letter-exchange"] = Exchange,
            ["x-dead-letter-routing-key"] = RetryQueue
        };
        _channel.QueueDeclare(Queue, durable: true, exclusive: false, autoDelete: false, arguments: mainArgs);
        _channel.QueueBind(Queue, Exchange, RoutingKey);

        // Retry queue: TTL then dead-letter back to main queue
        var retryArgs = new Dictionary<string, object>
        {
            ["x-message-ttl"] = RetryDelayMs,
            ["x-dead-letter-exchange"] = Exchange,
            ["x-dead-letter-routing-key"] = Queue
        };
        _channel.QueueDeclare(RetryQueue, durable: true, exclusive: false, autoDelete: false, arguments: retryArgs);
        _channel.QueueBind(RetryQueue, Exchange, RetryQueue);

        // DLQ: final stop
        _channel.QueueDeclare(DlqQueue, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(DlqQueue, Exchange, DlqQueue);

        // QoS (avoid worker being flooded)
        _channel.BasicQos(0, prefetchCount: 20, global: false);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += HandleMessageAsync;

        _channel.BasicConsume(
            queue: Queue,
            autoAck: false,
            consumer: consumer
        );

        return Task.CompletedTask;
    }

    private async Task HandleMessageAsync(object sender, BasicDeliverEventArgs ea)
    {
        if (_channel is null) return;

        try
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            var evt = JsonSerializer.Deserialize<OrderCreatedEvent>(json);

            if (evt is null)
                throw new InvalidOperationException("Invalid message payload");

            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<WorkerDbContext>();

            var exists = await db.ProcessedMessages
                .AnyAsync(x => x.MessageId == evt.OrderId.ToString());

            if (!exists)
            {
                db.ProcessedMessages.Add(new ProcessedMessage
                {
                    MessageId = evt.OrderId.ToString(),
                    EventType = "order.created"
                });

                await db.SaveChangesAsync();
            }

            _channel.BasicAck(ea.DeliveryTag, false);
        }
        catch (Exception)
        {
            var props = ea.BasicProperties;
            var retryCount = GetRetryCount(props?.Headers);

            // if we can’t read properties, just DLQ it
            if (props is null)
            {
                PublishToDlq(ea, retryCount);
                _channel.BasicAck(ea.DeliveryTag, false);
                return;
            }

            if (retryCount >= MaxRetries)
            {
                PublishToDlq(ea, retryCount);
                _channel.BasicAck(ea.DeliveryTag, false);
                return;
            }

            // bump retry count and send to retry queue by dead-lettering
            SetRetryCount(props, retryCount + 1);

            // dead-letter to RetryQueue (because main queue has x-dead-letter-routing-key = RetryQueue)
            _channel.BasicReject(ea.DeliveryTag, requeue: false);
        }
    }

    private void PublishToDlq(BasicDeliverEventArgs ea, int retryCount)
    {
        using var ch = _connection!.CreateModel();

        var props = ch.CreateBasicProperties();
        props.Persistent = true;
        props.ContentType = ea.BasicProperties?.ContentType ?? "application/json";
        props.Type = ea.BasicProperties?.Type;
        props.Headers = ea.BasicProperties?.Headers ?? new Dictionary<string, object>();
        props.Headers["x-final-retry-count"] = Encoding.UTF8.GetBytes(retryCount.ToString());

        ch.BasicPublish(
            exchange: Exchange,
            routingKey: DlqQueue,
            basicProperties: props,
            body: ea.Body
        );
    }


    private static int GetRetryCount(IDictionary<string, object>? headers)
    {
        if (headers is null) return 0;
        if (!headers.TryGetValue("x-retry-count", out var raw)) return 0;

        try
        {
            return raw switch
            {
                byte[] bytes => int.Parse(Encoding.UTF8.GetString(bytes)),
                int i => i,
                long l => (int)l,
                _ => 0
            };
        }
        catch { return 0; }
    }

    private static void SetRetryCount(IBasicProperties props, int value)
    {
        props.Headers ??= new Dictionary<string, object>();
        props.Headers["x-retry-count"] = Encoding.UTF8.GetBytes(value.ToString());
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }

    private record OrderCreatedEvent(Guid OrderId, Guid CustomerId, DateTime CreatedAtUtc);
}
