namespace InventoryService.Domain;

public class StockItem
{
    public Guid ProductId { get; private set; }
    public int Available { get; private set; }

    // Used by EF Core when it loads a stock item from the database
    private StockItem() { }

    public StockItem(Guid productId, int available)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("A product is required.", nameof(productId));

        ProductId = productId;
        SetAvailable(available);
    }

    public void SetAvailable(int available)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(available);
        Available = available;
    }
}
