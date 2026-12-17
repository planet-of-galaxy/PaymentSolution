using UnityEngine;
using UnityEngine.Scripting;

public class PaymentManager : MonoBehaviour
{
    [Header("WeChat Configuration")]
    [SerializeField] private string appId;

    [Header("Payment Parameters")]
    [SerializeField] private string partnerId;
    [SerializeField] private string prepayId;
    [SerializeField] private string nonceStr;
    [SerializeField] private string timeStamp;
    [SerializeField] private string sign;

    private const string BridgeClass =
        "com.demo.wechatpaybridge.WeChatPayBridge";

    private void Start()
    {
        Initialize();
    }

    public void Initialize()
    {
#if UNITY_ANDROID && !UNITY_EDITOR

        using var unityPlayer = new AndroidJavaClass(
            "com.unity3d.player.UnityPlayer"
        );

        using var activity =
            unityPlayer.GetStatic<AndroidJavaObject>(
                "currentActivity"
            );

        using var bridge = new AndroidJavaClass(BridgeClass);

        bool result = bridge.CallStatic<bool>(
            "init", activity, appId
        );

        Debug.Log($"WeChat Register: {result}");

        bool installed = bridge.CallStatic<bool>(
            "isWeChatInstalled"
        );

        Debug.Log($"WeChat Installed: {installed}");

#endif
    }

    public void Pay()
    {
#if UNITY_ANDROID && !UNITY_EDITOR

        using var bridge = new AndroidJavaClass(BridgeClass);

        bridge.CallStatic(
            "pay",
            partnerId,
            prepayId,
            nonceStr,
            timeStamp,
            sign
        );

        Debug.Log("WeChat payment requested");

#else

        Debug.Log("WeChat payment mock");

#endif
    }

    [Preserve]
    public void OnWeChatPayResult(string result)
    {
        Debug.Log($"WeChat payment result: {result}");

        switch (result)
        {
            case "0":
                Debug.Log("支付返回成功，等待后台确认");
                break;

            case "-1":
                Debug.LogError("支付失败");
                break;

            case "-2":
                Debug.Log("用户取消支付");
                break;

            default:
                Debug.LogWarning($"未知支付结果: {result}");
                break;
        }
    }
}