using RabbitMQ.Client;

namespace Api.Messaging;

public interface IRabbitHealth
{
    Task<bool> CanConnectAsync(CancellationToken ct);
}

public sealed class RabbitHealth : IRabbitHealth
{
    private readonly IConfiguration _cfg;

    public RabbitHealth(IConfiguration cfg) => _cfg = cfg;

    public async Task<bool> CanConnectAsync(CancellationToken ct)
    {
        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _cfg["Rabbit:Host"] ?? "localhost",
                Port = int.TryParse(_cfg["Rabbit:Port"], out var p) ? p : 5672,
                UserName = _cfg["Rabbit:User"] ?? "guest",
                Password = _cfg["Rabbit:Pass"] ?? "guest",
            };

            await using var conn = await factory.CreateConnectionAsync(ct);
            await using var ch = await conn.CreateChannelAsync();
            // If we got here, we can connect & open a channel.
            return await Task.FromResult(true);
        }
        catch
        {
            return await Task.FromResult(false);
        }
    }
}
