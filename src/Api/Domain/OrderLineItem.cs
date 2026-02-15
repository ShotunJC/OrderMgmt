namespace Api.Domain;

public class OrderLineItem
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OrderId { get; set; }
    public Order? Order { get; set; }

    public string ProductSku { get; set; } = "";
    public int Quantity { get; set; } // must be > 0
    public decimal UnitPrice { get; set; } // must be >= 0
}
