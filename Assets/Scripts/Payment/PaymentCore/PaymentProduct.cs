public sealed class PaymentProduct
{
    public string ProductId { get; private set; }
    public string ProductName { get; private set; }
    public string Description { get; private set; }
    public decimal Price { get; private set; }

    public PaymentProduct(
        string productId,
        string productName,
        string description,
        decimal price
    )
    {
        ProductId = productId;
        ProductName = productName;
        Description = description;
        Price = price;
    }
}
