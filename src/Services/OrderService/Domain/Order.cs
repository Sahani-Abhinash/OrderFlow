namespace OrderService.Domain;

public class Order
{
    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public int Quantity { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    // Used by EF Core when it loads an order from the database
    private Order() { }

    public Order(Guid productId, int quantity)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("A product is required.", nameof(productId));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        Id = Guid.CreateVersion7();
        ProductId = productId;
        Quantity = quantity;
        Status = OrderStatus.Pending;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public bool Confirm() => LeavePending(OrderStatus.Confirmed);

    public bool Reject() => LeavePending(OrderStatus.Rejected);

    // Confirmed and Rejected are final. Returns false if the order already has its result
    private bool LeavePending(OrderStatus result)
    {
        if (Status != OrderStatus.Pending)
            return false;

        Status = result;
        return true;
    }
}
