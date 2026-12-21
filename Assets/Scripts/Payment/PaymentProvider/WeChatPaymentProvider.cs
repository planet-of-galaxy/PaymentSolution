using System;
using System.Threading.Tasks;
using UnityEngine;

public class WeChatPaymentProvider : IPaymentProvider
{
    private const string BridgeClass =
        "com.demo.wechatpaybridge.WeChatPayBridge";

    private const int PaySupportedApi = 0x21020001;

    private readonly string _appId;

    private AndroidJavaClass _bridge;
    private WeChatPaymentCallback _callback;
    private WeChatPaymentRequest _currentRequest;

    public PaymentChannel Channel => PaymentChannel.WeChat;

    public bool IsInitialized { get; private set; }

    public event Action<PaymentResult> OnPaymentUpdated;

    public WeChatPaymentProvider(string appId)
    {
        _appId = appId;
    }

    #region Initialization

    public Task InitializeAsync()
    {
        if (IsInitialized)
            return Task.CompletedTask;

        if (Application.platform != RuntimePlatform.Android)
            throw new PlatformNotSupportedException();

        _bridge ??= new AndroidJavaClass(BridgeClass);

        using var unityPlayer = new AndroidJavaClass(
            "com.unity3d.player.UnityPlayer");

        using var activity = unityPlayer
            .GetStatic<AndroidJavaObject>("currentActivity");

        bool initialized = _bridge.CallStatic<bool>(
            "init", activity, _appId);

        if (!initialized)
            throw new InvalidOperationException(
                "WeChat SDK initialization failed.");

        _callback = WeChatPaymentCallback.Create(this);
        IsInitialized = true;

        return Task.CompletedTask;
    }

    #endregion

    #region Availability

    public bool IsAvailable
    {
        get
        {
            if (!IsInitialized || _bridge == null)
                return false;

            bool installed = _bridge.CallStatic<bool>(
                "isWeChatInstalled");

            int supportApi = _bridge.CallStatic<int>(
                "getWeChatSupportAPI");

            return installed && supportApi >= PaySupportedApi;
        }
    }

    #endregion

    #region Purchase

    public Task StartPurchaseAsync(PaymentRequest request)
    {
        if (!IsInitialized)
            throw new InvalidOperationException(
                "WeChat SDK is not initialized.");

        if (!IsAvailable)
            throw new InvalidOperationException(
                "WeChat payment is unavailable.");

        if (request is not WeChatPaymentRequest weChatRequest)
            throw new ArgumentException(
                "Invalid WeChat payment request.");

        if (_currentRequest != null)
            throw new InvalidOperationException(
                "Another payment is in progress.");

        _currentRequest = weChatRequest;

        try
        {
            if (!SendPaymentRequest(weChatRequest))
            {
                CompletePurchase(PaymentStatus.Failure, "WeChat SDK rejected the payment request.", "send_rejected");
            }
        }
        catch
        {
            _currentRequest = null;
            throw;
        }

        return Task.CompletedTask;
    }

    private bool SendPaymentRequest(WeChatPaymentRequest request)
    {
        // The bridge keeps the App ID for WXPayEntryActivity. Call the SDK here to observe sendReq's result.
        using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
        using var context = activity.Call<AndroidJavaObject>("getApplicationContext");
        using var factory = new AndroidJavaClass("com.tencent.mm.opensdk.openapi.WXAPIFactory");
        using var api = factory.CallStatic<AndroidJavaObject>("createWXAPI", context, _appId, true);
        using var payRequest = new AndroidJavaObject("com.tencent.mm.opensdk.modelpay.PayReq");
        payRequest.Set("appId", _appId);
        payRequest.Set("partnerId", request.PartnerId);
        payRequest.Set("prepayId", request.PrepayId);
        payRequest.Set("nonceStr", request.NonceStr);
        payRequest.Set("timeStamp", request.TimeStamp);
        payRequest.Set("packageValue", "Sign=WXPay");
        payRequest.Set("sign", request.Sign);
        return api.Call<bool>("sendReq", payRequest);
    }

    #endregion

    #region Callback

    public void HandlePaymentResult(string result)
    {
        if (_currentRequest == null)
            return;

        var (status, message) = result switch
        {
            "0" => (PaymentStatus.Verifying, "WeChat payment is awaiting server verification."),
            "-1" => (PaymentStatus.Failure, "WeChat payment failed."),
            "-2" => (PaymentStatus.Cancelled, "WeChat payment was cancelled."),
            _ => (PaymentStatus.Unknown, "WeChat returned an unknown payment result."),
        };

        CompletePurchase(status, message, status == PaymentStatus.Verifying ? null : result);
    }

    private void CompletePurchase(PaymentStatus status, string message, string errorCode)
    {
        var paymentResult = new PaymentResult(status, message, _currentRequest.OrderId, Channel, errorCode);
        _currentRequest = null;

        OnPaymentUpdated?.Invoke(paymentResult);
    }

    #endregion

    #region Dispose

    public void Dispose()
    {
        if (_callback != null)
        {
            _callback.Release();
            _callback = null;
        }

        _bridge?.Dispose();
        _bridge = null;

        _currentRequest = null;
        IsInitialized = false;

        OnPaymentUpdated = null;
    }

    #endregion
}
