using Api.Domain;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace Api.Data;

public static class SeedData
{
    // SADC member states list (16) :contentReference[oaicite:2]{index=2}
    // Currency codes ISO 4217 (ZWG for Zimbabwe Gold) :contentReference[oaicite:3]{index=3}
    private static readonly (string CountryCode, string CountryName, string CurrencyCode)[] Sadc =
    [
        ("AO", "Angola", "AOA"),
        ("BW", "Botswana", "BWP"),
        ("KM", "Comoros", "KMF"),
        ("CD", "DRC", "CDF"),
        ("SZ", "Eswatini", "SZL"),
        ("LS", "Lesotho", "LSL"),
        ("MG", "Madagascar", "MGA"),
        ("MW", "Malawi", "MWK"),
        ("MU", "Mauritius", "MUR"),
        ("MZ", "Mozambique", "MZN"),
        ("NA", "Namibia", "NAD"),
        ("SC", "Seychelles", "SCR"),
        ("ZA", "South Africa", "ZAR"),
        ("TZ", "Tanzania", "TZS"),
        ("ZM", "Zambia", "ZMW"),
        ("ZW", "Zimbabwe", "ZWG"),
    ];

    public static async Task EnsureSeededAsync(AppDbContext db, int orderCount, CancellationToken ct = default)
    {
        // Guard: only seed if DB is empty-ish
        var hasOrders = await db.Orders.AnyAsync(ct);
        if (hasOrders) return;

        // Create customers (e.g., 200 customers spread across SADC)
        var customers = new List<Customer>();
        for (int i = 0; i < 200; i++)
        {
            var (cc, cn, cur) = Sadc[i % Sadc.Length];

            customers.Add(new Customer
            {
                Id = Guid.NewGuid(),
                Name = $"{cn} Customer {i + 1}",
                Email = $"customer{i + 1}@example.com",
                CountryCode = cc
            });
        }

        db.Customers.AddRange(customers);
        await db.SaveChangesAsync(ct);

        // Orders + line items
        var rng = Random.Shared;
        var orders = new List<Order>(orderCount);
        var lineItems = new List<OrderLineItem>(orderCount * 2);

        for (int i = 0; i < orderCount; i++)
        {
            var cust = customers[rng.Next(customers.Count)];
            var sadcRow = Sadc.First(x => x.CountryCode == cust.CountryCode);

            var orderId = Guid.NewGuid();
            var createdAt = DateTime.UtcNow.AddDays(-rng.Next(0, 120));

            // Pick a status distribution you want
            var status = (OrderStatus)rng.Next(0, 3); // adjust if your enum differs

            var order = new Order
            {
                Id = orderId,
                CustomerId = cust.Id,
                CurrencyCode = sadcRow.CurrencyCode,
                Status = status,
                CreatedAtUtc = createdAt
            };

            // If you use RowVersion/ETag and need a value in non-SQLServer providers
            // order.BumpRowVersion(); // call if you implemented it

            // 1–4 line items
            var items = rng.Next(1, 5);
            decimal total = 0m;

            for (int j = 0; j < items; j++)
            {
                var qty = rng.Next(1, 6);
                var unit = Math.Round((decimal)(rng.NextDouble() * 500 + 10), 2);
                total += qty * unit;

                lineItems.Add(new OrderLineItem
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    ProductSku = $"SKU-{rng.Next(1000, 9999)}",
                    Quantity = qty,
                    UnitPrice = unit
                });
            }

            order.TotalAmount = Math.Round(total, 2);

            orders.Add(order);
        }

        // Bulk-ish inserts: batch in chunks to avoid huge ChangeTracker overhead
        const int batchSize = 250;

        for (int offset = 0; offset < orders.Count; offset += batchSize)
        {
            var batchOrders = orders.Skip(offset).Take(batchSize).ToList();
            var batchOrderIds = batchOrders.Select(o => o.Id).ToHashSet();
            var batchItems = lineItems.Where(li => batchOrderIds.Contains(li.OrderId)).ToList();

            db.Orders.AddRange(batchOrders);
            db.OrderLineItems.AddRange(batchItems);

            await db.SaveChangesAsync(ct);

            db.ChangeTracker.Clear();
        }
    }
}
