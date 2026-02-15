namespace Messaging;

public static class RabbitNames
{
    public const string Exchange = "ordermgmt.events";

    public const string OrderCreatedRoutingKey = "order.created";

    public const string OrdersQueue = "ordermgmt.orders";
    public const string OrdersRetryQueue = "ordermgmt.orders.retry";
    public const string OrdersDlq = "ordermgmt.orders.dlq";
}
