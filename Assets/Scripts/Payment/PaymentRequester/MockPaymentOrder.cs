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
    public WeChatPaymentParameters WeChat { get; }

    [JsonConstructor, Preserve]
    public MockPaymentOrder(
        string orderId, string userId, string productId, long credits, long priceCents, string currency,
        string status, WeChatPaymentParameters weChat = null)
    {
        OrderId = orderId;
        UserId = userId;
        ProductId = productId;
        Credits = credits;
        PriceCents = priceCents;
        Currency = currency;
        Status = status;
        WeChat = weChat;
    }
}

public sealed class WeChatPaymentParameters
{
    public string PartnerId { get; }
    public string PrepayId { get; }
    public string NonceStr { get; }
    public string TimeStamp { get; }
    public string Sign { get; }

    [JsonConstructor, Preserve]
    public WeChatPaymentParameters(string partnerId, string prepayId, string nonceStr, string timeStamp, string sign)
    {
        PartnerId = partnerId;
        PrepayId = prepayId;
        NonceStr = nonceStr;
        TimeStamp = timeStamp;
        Sign = sign;
    }

    public bool IsComplete => !string.IsNullOrWhiteSpace(PartnerId)
        && !string.IsNullOrWhiteSpace(PrepayId)
        && !string.IsNullOrWhiteSpace(NonceStr)
        && !string.IsNullOrWhiteSpace(TimeStamp)
        && !string.IsNullOrWhiteSpace(Sign);
}
