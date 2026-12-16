using System;

public enum PaymentChannel
{
    WeChat,
    Alipay,
    Paddle,
    GooglePlay,
    AppleIAP
}

public enum PaymentStatus
{
    Failed,
    Cancelled,
    Pending,
    Submitted,
    Succeeded
}

public sealed class PaymentProduct
{
    public PaymentProduct(string id, string title, string description, string localizedPrice, string currencyCode)
    {
        Id = id;
        Title = title;
        Description = description;
        LocalizedPrice = localizedPrice;
        CurrencyCode = currencyCode;
    }

    public string Id { get; }
    public string Title { get; }
    public string Description { get; }
    public string LocalizedPrice { get; }
    public string CurrencyCode { get; }
}

public sealed class PaymentRequest
{
    public PaymentRequest(string productId, string orderId = null)
    {
        if (string.IsNullOrWhiteSpace(productId))
            throw new ArgumentException("A product ID is required.", nameof(productId));

        ProductId = productId;
        OrderId = orderId;
    }

    public string ProductId { get; }

    /// <summary>外部渠道使用的服务端订单号。</summary>
    public string OrderId { get; }
}

public sealed class PaymentResult
{
    public PaymentResult(
        PaymentChannel channel,
        PaymentStatus status,
        string productId,
        string orderId = null,
        string transactionId = null,
        string verificationData = null,
        string errorMessage = null)
    {
        Channel = channel;
        Status = status;
        ProductId = productId;
        OrderId = orderId;
        TransactionId = transactionId;
        VerificationData = verificationData;
        ErrorMessage = errorMessage;
    }

    public PaymentChannel Channel { get; }

    /// <summary>Submitted 表示渠道已提交交易，到账以服务端验单为准。</summary>
    public PaymentStatus Status { get; }

    public string ProductId { get; }
    public string OrderId { get; }
    public string TransactionId { get; }

    /// <summary>供服务端验单的渠道凭证。</summary>
    public string VerificationData { get; }

    public string ErrorMessage { get; }
}
