public sealed class PaymentResult
{
    public PaymentStatus Status { get; private set; }
    public string Message { get; private set; }

    public PaymentResult(PaymentStatus status, string message)
    {
        Status = status;
        Message = message;
    }
}
