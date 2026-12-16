using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine.Purchasing;

/// <summary>在 Unity 主线程管理支付渠道及其生命周期。</summary>
public sealed class PaymentManager : IDisposable
{
    private readonly Dictionary<PaymentChannel, IPaymentProvider> providers;
    private bool disposed;

    public PaymentManager(IEnumerable<IPaymentProvider> providers)
    {
        if (providers == null)
            throw new ArgumentNullException(nameof(providers));

        this.providers = providers.ToDictionary(provider => provider.Channel);
        foreach (var provider in this.providers.Values)
            provider.OnPaymentUpdated += ForwardPaymentUpdate;
    }

    public event Action<PaymentResult> OnPaymentUpdated;

    public static PaymentManager CreateDefault(
        IEnumerable<ProductDefinition> iapCatalog,
        IPaddlePaymentGateway paddleGateway = null)
    {
        var catalog = (iapCatalog ?? throw new ArgumentNullException(nameof(iapCatalog))).ToArray();
        return new PaymentManager(new IPaymentProvider[]
        {
            new WeChatPaymentProvider(),
            new AlipayPaymentProvider(),
            new PaddlePaymentProvider(paddleGateway),
            new GooglePlayPaymentProvider(catalog),
            new AppleIAPPaymentProvider(catalog)
        });
    }

    public bool IsAvailable(PaymentChannel channel)
    {
        ThrowIfDisposed();
        return providers.TryGetValue(channel, out var provider) && provider.IsAvailable;
    }

    public bool IsInitialized(PaymentChannel channel)
    {
        ThrowIfDisposed();
        return providers.TryGetValue(channel, out var provider) && provider.IsInitialized;
    }

    public Task InitializeAsync(PaymentChannel channel)
    {
        return GetProvider(channel).InitializeAsync();
    }

    public Task InitializeAsync()
    {
        ThrowIfDisposed();
        return Task.WhenAll(providers.Values.Where(provider => provider.IsAvailable).Select(InitializeProviderAsync));
    }

    public Task<IReadOnlyList<PaymentProduct>> GetProductsAsync(PaymentChannel channel, IReadOnlyList<string> productIds)
    {
        return GetProvider(channel).GetProductsAsync(productIds);
    }

    public Task PurchaseAsync(PaymentChannel channel, PaymentRequest request)
    {
        return GetProvider(channel).PurchaseAsync(request);
    }

    public Task RecoverPurchasesAsync(PaymentChannel channel)
    {
        return GetProvider(channel).RecoverPurchasesAsync();
    }

    public Task ConfirmPurchaseAsync(PaymentChannel channel, string transactionId)
    {
        if (GetProvider(channel) is IAPPaymentProvider iapProvider)
            return iapProvider.ConfirmPurchaseAsync(transactionId);

        throw new NotSupportedException($"{channel} does not support store transaction confirmation.");
    }

    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;
        OnPaymentUpdated = null;
        var errors = new List<Exception>();
        foreach (var provider in providers.Values)
        {
            provider.OnPaymentUpdated -= ForwardPaymentUpdate;
            try
            {
                provider.Dispose();
            }
            catch (Exception exception)
            {
                errors.Add(exception);
            }
        }

        providers.Clear();
        if (errors.Count > 0)
            throw new AggregateException(errors);
    }

    private IPaymentProvider GetProvider(PaymentChannel channel)
    {
        ThrowIfDisposed();
        if (providers.TryGetValue(channel, out var provider))
            return provider;

        throw new KeyNotFoundException($"No provider is registered for {channel}.");
    }

    private void ThrowIfDisposed()
    {
        if (disposed)
            throw new ObjectDisposedException(nameof(PaymentManager));
    }

    private static async Task InitializeProviderAsync(IPaymentProvider provider)
    {
        await provider.InitializeAsync();
    }

    private void ForwardPaymentUpdate(PaymentResult result)
    {
        PaymentProvider.NotifySubscribers(OnPaymentUpdated, result);
    }
}
