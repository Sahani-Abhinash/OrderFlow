using Microsoft.EntityFrameworkCore;
using OrderService.Domain;

namespace OrderService.Data;

public class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(order =>
        {
            order.ToTable("orders", table =>
                table.HasCheckConstraint("ck_orders_quantity_positive", "quantity > 0"));

            order.HasKey(o => o.Id);
            order.Property(o => o.Id).HasColumnName("id").ValueGeneratedNever();
            order.Property(o => o.ProductId).HasColumnName("product_id");
            order.Property(o => o.Quantity).HasColumnName("quantity");
            order.Property(o => o.CreatedAt).HasColumnName("created_at");

            // Stored as text, so the table is readable and reordering the enum is safe
            order.Property(o => o.Status).HasColumnName("status")
                .HasConversion<string>().HasMaxLength(20);
        });
    }
}
