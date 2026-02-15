namespace Messaging;

public sealed record OrderCreatedEvent(
    Guid OrderId,
    Guid CustomerId,
    string CurrencyCode,
    decimal TotalAmount,
    DateTime CreatedAtUtc
);
