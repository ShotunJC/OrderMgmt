namespace Api.Domain;

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public string CurrencyCode { get; set; } = "ZAR"; // ISO 4217
    public decimal TotalAmount { get; set; } // computed server-side

    public List<OrderLineItem> LineItems { get; set; } = new();

    public byte[]? RowVersion { get; set; }

    public void RecalculateTotal()
    {
        TotalAmount = LineItems.Sum(li => li.Quantity * li.UnitPrice);
    }

    public void BumpRowVersion()
    {
        RowVersion = Guid.NewGuid().ToByteArray();
    }
}
