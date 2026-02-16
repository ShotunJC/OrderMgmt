using Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLineItem> OrderLineItems => Set<OrderLineItem>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Customer>(e =>
        {
            e.ToTable("Customers");
            e.HasKey(x => x.Id);

            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Email).HasMaxLength(320).IsRequired();
            e.Property(x => x.CountryCode).HasMaxLength(2).IsUnicode(false).IsRequired();
            e.Property(x => x.CreatedAtUtc).IsRequired();

            e.HasIndex(x => x.Email).IsUnique();
        });

        b.Entity<Order>(e =>
        {
            e.ToTable("Orders");
            e.HasKey(x => x.Id);

            e.Property(x => x.Status).IsRequired();
            e.Property(x => x.CreatedAtUtc).IsRequired();

            e.Property(x => x.CurrencyCode).HasMaxLength(3).IsUnicode(false).IsRequired();
            e.Property(x => x.TotalAmount).HasPrecision(18, 2).IsRequired();

            if (Database.IsSqlServer())
            {
                e.Property(x => x.RowVersion)
                    .IsRowVersion()
                    .IsConcurrencyToken();
            }
            else
            {
                e.Property(x => x.RowVersion)
                    .IsConcurrencyToken();
            }


            e.HasOne(x => x.Customer)
                .WithMany(c => c.Orders)
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Required index from brief
            e.HasIndex(x => new { x.CustomerId, x.Status, x.CreatedAtUtc })
             .HasDatabaseName("IX_Orders_CustomerId_Status_CreatedAt");
        });

        b.Entity<OrderLineItem>(e =>
        {
            e.ToTable("OrderLineItems");
            e.HasKey(x => x.Id);

            e.Property(x => x.ProductSku).HasMaxLength(64).IsUnicode(false).IsRequired();
            e.Property(x => x.Quantity).IsRequired();
            e.Property(x => x.UnitPrice).HasPrecision(18, 2).IsRequired();

            e.HasOne(x => x.Order)
                .WithMany(o => o.LineItems)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(x => x.OrderId);
        });

        b.Entity<IdempotencyRecord>(e =>
        {
            e.ToTable("IdempotencyRecords");
            e.HasKey(x => x.Id);
            e.Property(x => x.Key).HasMaxLength(200).IsRequired();
            e.Property(x => x.Route).HasMaxLength(300).IsRequired();
            e.Property(x => x.ResponseBody).IsRequired();
            e.Property(x => x.CreatedAtUtc).IsRequired();
            e.HasIndex(x => new { x.Key, x.Route }).IsUnique();
        });

    }
}
