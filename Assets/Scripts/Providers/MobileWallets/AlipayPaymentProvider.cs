public sealed class AlipayPaymentProvider : UnavailablePaymentProvider
{
    public AlipayPaymentProvider() : base(PaymentChannel.Alipay)
    {
    }
}
