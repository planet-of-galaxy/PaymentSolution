using UnityEngine;
using UnityEngine.Scripting;

public sealed class WeChatPaymentCallback : MonoBehaviour
{
    // The Android bridge sends Unity messages to this GameObject name.
    private const string GameObjectName = "PaymentManager";

    private WeChatPaymentProvider provider;

    internal static WeChatPaymentCallback Create(WeChatPaymentProvider provider)
    {
        var callbackObject = new GameObject(GameObjectName);
        var callback = callbackObject.AddComponent<WeChatPaymentCallback>();
        callback.provider = provider;
        DontDestroyOnLoad(callbackObject);
        return callback;
    }

    internal void Release()
    {
        provider = null;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    [Preserve]
    public void OnWeChatPayResult(string result)
    {
        provider?.HandlePaymentResult(result);
    }

    private void OnApplicationQuit()
    {
        provider?.Dispose();
    }
}
