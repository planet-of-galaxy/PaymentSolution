public sealed class PaymentResult
{
    public PaymentStatus Status { get; private set; }
    public string Message { get; private set; }
    public string OrderId { get; }
    public PaymentChannel? Channel { get; }
    public string ErrorCode { get; }

    public PaymentResult(PaymentStatus status, string message)
        : this(status, message, null, null, null)
    {
    }

    public PaymentResult(PaymentStatus status, string message, string orderId, PaymentChannel? channel, string errorCode)
    {
        Status = status;
        Message = message;
        OrderId = orderId;
        Channel = channel;
        ErrorCode = errorCode;
    }
}
