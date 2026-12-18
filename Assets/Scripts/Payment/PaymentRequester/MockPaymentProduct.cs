using Newtonsoft.Json;
using UnityEngine.Scripting;

public sealed class MockPaymentProduct
{
    public string ProductId { get; }
    public string Name { get; }
    public long Credits { get; }
    public long PriceCents { get; }
    public string Currency { get; }

    [JsonConstructor, Preserve]
    public MockPaymentProduct(string productId, string name, long credits, long priceCents, string currency)
    {
        ProductId = productId;
        Name = name;
        Credits = credits;
        PriceCents = priceCents;
        Currency = currency;
    }
}
