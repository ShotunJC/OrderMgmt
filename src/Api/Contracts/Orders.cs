using Api.Domain;

namespace Api.Contracts;

public sealed record CreateOrderLineItemRequest(string ProductSku, int Quantity, decimal UnitPrice);

public sealed record CreateOrderRequest(
    Guid CustomerId,
    string CurrencyCode,
    IReadOnlyList<CreateOrderLineItemRequest> LineItems
);

public sealed record OrderLineItemResponse(
    Guid Id,
    string ProductSku,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal
);

public sealed record OrderResponse(
    Guid Id,
    Guid CustomerId,
    OrderStatus Status,
    DateTime CreatedAtUtc,
    string CurrencyCode,
    decimal TotalAmount,
    IReadOnlyList<OrderLineItemResponse> LineItems,
    string ETag // base64 rowversion
);

public sealed record UpdateOrderStatusRequest(OrderStatus NewStatus);
