using System;
using System.Net;

public sealed class PaymentRequestException : Exception
{
    public HttpStatusCode StatusCode { get; }
    public string ErrorCode { get; }

    public PaymentRequestException(HttpStatusCode statusCode, string errorCode, string message)
        : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
    }
}
