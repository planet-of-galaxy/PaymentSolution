public class WeChatPaymentRequest : PaymentRequest
{
    public override PaymentChannel Channel
        => PaymentChannel.WeChat;

    public string PartnerId { get; set; }

    public string PrepayId { get; set; }

    public string NonceStr { get; set; }

    public string TimeStamp { get; set; }

    public string Sign { get; set; }
}