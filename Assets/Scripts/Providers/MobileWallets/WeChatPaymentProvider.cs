public sealed class WeChatPaymentProvider : UnavailablePaymentProvider
{
    public WeChatPaymentProvider() : base(PaymentChannel.WeChat)
    {
    }
}
