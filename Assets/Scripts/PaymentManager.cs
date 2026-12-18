using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public sealed class PaymentManager
{
    public static PaymentManager Instance { get; } = new PaymentManager();

    private readonly Dictionary<PaymentChannel, IPaymentProvider> providers = new();
    private string weChatAppId;
    private Task initialization;

    private PaymentManager()
    {
    }

    public Task InitializeAsync(string appId)
    {
        if (string.IsNullOrWhiteSpace(appId))
        {
            throw new ArgumentException("A WeChat App ID is required.", nameof(appId));
        }

        if (weChatAppId == null)
        {
            var provider = new WeChatPaymentProvider(appId);
            providers.Add(provider.Channel, provider);
            weChatAppId = appId;
        }
        else if (weChatAppId != appId)
        {
            throw new InvalidOperationException("PaymentManager is already configured with a different WeChat App ID.");
        }

        if (initialization == null || initialization.IsCompleted)
        {
            var tasks = new List<Task>(providers.Count);
            foreach (var provider in providers.Values)
            {
                if (!provider.IsInitialized)
                {
                    tasks.Add(InitializeProviderAsync(provider));
                }
            }

            initialization = Task.WhenAll(tasks);
        }

        return initialization;
    }

    public IPaymentProvider GetProvider(PaymentChannel channel)
    {
        return providers.TryGetValue(channel, out var provider) ? provider : null;
    }

    public async Task<PaymentResult> PurchaseAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        var provider = GetProvider(request.Channel);
        if (provider == null || !provider.IsAvailable)
        {
            throw new InvalidOperationException("The payment provider is unavailable.");
        }

        var completion = new TaskCompletionSource<PaymentResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        void HandlePaymentUpdated(PaymentResult result)
        {
            if (result.OrderId == request.OrderId && result.Channel == request.Channel)
            {
                completion.TrySetResult(result);
            }
        }

        provider.OnPaymentUpdated += HandlePaymentUpdated;
        try
        {
            using var registration = cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
            cancellationToken.ThrowIfCancellationRequested();
            await provider.StartPurchaseAsync(request);
            return await completion.Task;
        }
        finally
        {
            provider.OnPaymentUpdated -= HandlePaymentUpdated;
        }
    }

    private static async Task InitializeProviderAsync(IPaymentProvider provider)
    {
        try
        {
            await provider.InitializeAsync();
        }
        catch (PlatformNotSupportedException)
        {
            // Keep the provider registered so callers can inspect its availability.
        }
    }
}
