using System;
using System.Threading.Tasks;

public interface IPaymentProvider : IDisposable
{
    PaymentChannel Channel { get; }
    bool IsInitialized { get; }
    bool IsAvailable { get; }

    event Action<PaymentResult> OnPaymentUpdated;

    Task InitializeAsync();
    Task StartPurchaseAsync(PaymentRequest request);
}
