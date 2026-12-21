using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public static class PaymentRequester
{
    public const string BaseUrl = "http://127.0.0.1:8787";

    private const string ProductsPath = "payment/products";
    private const string ChannelsPath = "payment/channels";
    private const string OrdersPath = "payment/orders";
    private const string OrderPathPrefix = OrdersPath + "/";
    private const string CompletePaymentPath = "mock/payment/complete";
    private const string PayMockOrderPath = "mock/payment/pay";
    private const string BalancePath = "user/balance";
    private const string ConsumeCreditsPath = "user/credits/consume";

    private static readonly HttpClient Client = new HttpClient
    {
        Timeout = TimeSpan.FromSeconds(15),
    };

    private static readonly Uri BaseUri = new Uri(BaseUrl + "/");

    public static Task<MockPaymentProduct[]> GetProductsAsync(CancellationToken cancellationToken = default, Uri serverUri = null)
    {
        return SendAsync<MockPaymentProduct[]>(HttpMethod.Get, ProductsPath, null, cancellationToken, serverUri);
    }

    public static Task<string[]> GetChannelsAsync(CancellationToken cancellationToken, Uri serverUri)
    {
        return SendAsync<string[]>(HttpMethod.Get, ChannelsPath, null, cancellationToken, serverUri);
    }

    public static Task<MockPaymentOrder> CreateOrderAsync(
        string productId, string userId = null, CancellationToken cancellationToken = default,
        PaymentChannel? channel = null, Uri serverUri = null)
    {
        var body = new JObject { ["productId"] = productId };
        if (channel.HasValue)
        {
            body["channel"] = channel == PaymentChannel.WeChatTest
                ? "wechat_test"
                : channel.Value.ToString().ToLowerInvariant();
        }
        AddUserId(body, userId);
        return SendAsync<MockPaymentOrder>(HttpMethod.Post, OrdersPath, body, cancellationToken, serverUri);
    }

    public static Task<MockPaymentOrder> GetOrderAsync(
        string orderId, CancellationToken cancellationToken = default, Uri serverUri = null)
    {
        var path = OrderPathPrefix + Uri.EscapeDataString(orderId);
        return SendAsync<MockPaymentOrder>(HttpMethod.Get, path, null, cancellationToken, serverUri);
    }

    public static Task<MockPaymentOrder> PayMockOrderAsync(string orderId, CancellationToken cancellationToken, Uri serverUri)
    {
        var body = new JObject { ["orderId"] = orderId };
        return SendAsync<MockPaymentOrder>(HttpMethod.Post, PayMockOrderPath, body, cancellationToken, serverUri);
    }

    public static Task<MockPaymentOrder> CompletePaymentAsync(
        string orderId, PaymentStatus result, CancellationToken cancellationToken = default, Uri serverUri = null)
    {
        var body = new JObject
        {
            ["orderId"] = orderId,
            ["result"] = result switch
            {
                PaymentStatus.Success => "success",
                PaymentStatus.Failure => "failed",
                PaymentStatus.Cancelled => "cancelled",
                _ => throw new ArgumentOutOfRangeException(nameof(result), result, "Expected a final payment result."),
            },
        };
        return SendAsync<MockPaymentOrder>(HttpMethod.Post, CompletePaymentPath, body, cancellationToken, serverUri);
    }

    public static Task<MockPaymentBalance> GetBalanceAsync(
        string userId = null, CancellationToken cancellationToken = default)
    {
        var path = BalancePath;
        if (userId != null)
        {
            path += "?userId=" + Uri.EscapeDataString(userId);
        }

        return SendAsync<MockPaymentBalance>(HttpMethod.Get, path, null, cancellationToken);
    }

    public static Task<MockPaymentBalance> ConsumeCreditsAsync(
        long credits, string userId = null, CancellationToken cancellationToken = default)
    {
        var body = new JObject { ["credits"] = credits };
        AddUserId(body, userId);
        return SendAsync<MockPaymentBalance>(HttpMethod.Post, ConsumeCreditsPath, body, cancellationToken);
    }

    private static void AddUserId(JObject body, string userId)
    {
        if (userId != null)
        {
            body["userId"] = userId;
        }
    }

    private static async Task<T> SendAsync<T>(
        HttpMethod method, string path, JObject body, CancellationToken cancellationToken, Uri serverUri = null)
        where T : class
    {
        using var request = new HttpRequestMessage(method, new Uri(serverUri ?? BaseUri, path));
        if (body != null)
        {
            request.Content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8, "application/json");
        }

        using var response = await Client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            JObject error = null;
            try
            {
                error = JObject.Parse(json)["error"] as JObject;
            }
            catch (JsonException)
            {
                // A proxy or gateway may return a non-JSON error response.
            }

            throw new PaymentRequestException(
                response.StatusCode,
                (string)error?["code"],
                (string)error?["message"] ?? $"Payment request failed with HTTP {(int)response.StatusCode}.");
        }

        return JsonConvert.DeserializeObject<T>(json)
            ?? throw new JsonSerializationException("The payment server returned an empty response.");
    }
}
