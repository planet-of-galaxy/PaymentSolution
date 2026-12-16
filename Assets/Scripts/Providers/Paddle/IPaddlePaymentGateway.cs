using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>由项目后端提供 Paddle 商品、结账链接和订单状态。</summary>
public interface IPaddlePaymentGateway : IDisposable
{
    bool IsAvailable { get; }

    Task InitializeAsync();
    Task<IReadOnlyList<PaymentProduct>> GetProductsAsync(IReadOnlyList<string> productIds);

    /// <summary>获取指定服务端订单的 Paddle checkout.url。</summary>
    Task<Uri> GetCheckoutUriAsync(PaymentRequest request);

    /// <summary>同步当前账号的未完成订单及其最新状态。</summary>
    Task<IReadOnlyList<PaymentResult>> RecoverPurchasesAsync();
}
