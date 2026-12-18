using System;
using System.Collections.Generic;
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
