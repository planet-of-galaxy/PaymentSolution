using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public interface IPaymentProvider : IDisposable
{
    PaymentChannel Channel { get; }
    bool IsInitialized { get; }
    bool IsAvailable { get; }

    Task InitializeAsync();
    Task<IReadOnlyList<PaymentProduct>> GetProductsAsync(IReadOnlyList<string> productIds);

    /// <summary>发起支付，通过 OnPaymentUpdated 接收后续状态。</summary>
    Task PurchaseAsync(PaymentRequest request);

    Task RecoverPurchasesAsync();

    event Action<PaymentResult> OnPaymentUpdated;
}
