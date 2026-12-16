using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public abstract class UnavailablePaymentProvider : PaymentProvider
{
    protected UnavailablePaymentProvider(PaymentChannel channel) : base(channel) { }

    protected override bool IsSupported => false;
    protected override Task InitializeCoreAsync() => throw new NotSupportedException();
    protected override Task<IReadOnlyList<PaymentProduct>> GetProductsCoreAsync(IReadOnlyList<string> productIds)
        => throw new NotSupportedException();
    protected override Task PurchaseCoreAsync(PaymentRequest request) => throw new NotSupportedException();
    protected override Task RecoverPurchasesCoreAsync() => throw new NotSupportedException();
    protected override void DisposeCore() { }
}
