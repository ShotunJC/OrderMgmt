namespace Api.Domain;

public class Customer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string CountryCode { get; set; } = ""; // ISO 3166-1 alpha-2
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public List<Order> Orders { get; set; } = new();
}
