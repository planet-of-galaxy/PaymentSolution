using Newtonsoft.Json;
using UnityEngine.Scripting;

public sealed class MockPaymentOrder
{
    public string OrderId { get; }
    public string UserId { get; }
    public string ProductId { get; }
    public long Credits { get; }
    public long PriceCents { get; }
    public string Currency { get; }
    public string Status { get; }

    [JsonConstructor, Preserve]
    public MockPaymentOrder(
        string orderId, string userId, string productId, long credits, long priceCents, string currency, string status)
    {
        OrderId = orderId;
        UserId = userId;
        ProductId = productId;
        Credits = credits;
        PriceCents = priceCents;
        Currency = currency;
        Status = status;
    }
}
