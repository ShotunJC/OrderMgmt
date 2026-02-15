namespace Api.Domain;

public static class OrderStatusRules
{
    public static bool IsValidTransition(OrderStatus from, OrderStatus to)
    {
        if (from == to) return true;

        return from switch
        {
            OrderStatus.Pending => to is OrderStatus.Paid or OrderStatus.Cancelled,
            OrderStatus.Paid => to is OrderStatus.Fulfilled or OrderStatus.Cancelled,
            OrderStatus.Fulfilled => false,
            OrderStatus.Cancelled => false,
            _ => false
        };
    }
}
