using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public sealed class PaddlePaymentProvider : PaymentProvider
{
    private readonly IPaddlePaymentGateway gateway;

    public PaddlePaymentProvider(IPaddlePaymentGateway gateway = null) : base(PaymentChannel.Paddle)
    {
        this.gateway = gateway;
    }

    protected override bool IsSupported => gateway?.IsAvailable == true;

    protected override Task InitializeCoreAsync()
    {
        return gateway.InitializeAsync();
    }

    protected override Task<IReadOnlyList<PaymentProduct>> GetProductsCoreAsync(IReadOnlyList<string> productIds)
    {
        return gateway.GetProductsAsync(productIds);
    }

    protected override async Task PurchaseCoreAsync(PaymentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.OrderId))
            throw new ArgumentException("Paddle requires a server order ID.", nameof(request));

        var checkoutUri = await gateway.GetCheckoutUriAsync(request);
        ThrowIfDisposed();
        if (checkoutUri == null || !checkoutUri.IsAbsoluteUri || checkoutUri.Scheme != Uri.UriSchemeHttps ||
            string.IsNullOrEmpty(checkoutUri.Host) || !string.IsNullOrEmpty(checkoutUri.UserInfo))
        {
            throw new InvalidOperationException("The server did not return a valid HTTPS checkout URL.");
        }

        Application.OpenURL(checkoutUri.AbsoluteUri);
        Publish(new PaymentResult(Channel, PaymentStatus.Pending, request.ProductId, orderId: request.OrderId));
    }

    protected override async Task RecoverPurchasesCoreAsync()
    {
        var updates = await gateway.RecoverPurchasesAsync();
        ThrowIfDisposed();
        foreach (var update in updates)
        {
            if (update?.Channel == Channel)
                Publish(update);
        }
    }

    protected override void DisposeCore()
    {
        gateway?.Dispose();
    }
}
