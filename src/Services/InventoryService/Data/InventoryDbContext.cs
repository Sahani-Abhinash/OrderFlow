using InventoryService.Domain;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Data;

public class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public DbSet<StockItem> StockItems => Set<StockItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StockItem>(item =>
        {
            item.ToTable("stock_items", table =>
                table.HasCheckConstraint("ck_stock_items_available_not_negative", "available >= 0"));

            // One row per product, so the product ID is the key
            item.HasKey(i => i.ProductId);
            item.Property(i => i.ProductId).HasColumnName("product_id").ValueGeneratedNever();
            item.Property(i => i.Available).HasColumnName("available");
        });
    }
}
