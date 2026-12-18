public sealed class PaymentRequest
{
    public PaymentProduct Product { get; private set; }
    public string UserId { get; private set; }
    public string OrderId { get; private set; }
    public PaymentChannel Channel { get; private set; }

    public PaymentRequest(PaymentProduct product, string userId, string orderId, PaymentChannel channel)
    {
        Product = product;
        UserId = userId;
        OrderId = orderId;
        Channel = channel;
    }
}
