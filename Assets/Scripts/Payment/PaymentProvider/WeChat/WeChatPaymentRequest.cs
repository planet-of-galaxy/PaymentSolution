public class WeChatPaymentRequest : PaymentRequest
{
    public WeChatPaymentRequest(PaymentProduct product, string userId, string orderId)
        : base(product, userId, orderId, PaymentChannel.WeChat)
    {
    }

    public string PartnerId { get; set; }

    public string PrepayId { get; set; }

    public string NonceStr { get; set; }

    public string TimeStamp { get; set; }

    public string Sign { get; set; }
}