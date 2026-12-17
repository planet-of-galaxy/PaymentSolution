using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Test : MonoBehaviour
{

    [SerializeField]
    private string appId = "";

    // Start is called before the first frame update
    void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR

        using var unityPlayer = new AndroidJavaClass(
            "com.unity3d.player.UnityPlayer"
        );

        using var activity =
            unityPlayer.GetStatic<AndroidJavaObject>(
                "currentActivity"
            );

        using var bridge = new AndroidJavaClass(
            "com.demo.wechatpaybridge.WeChatPayBridge"
        );

        bool result = bridge.CallStatic<bool>(
            "init", activity, appId
        );

        Debug.Log($"WeChat Register: {result}");

        bool installed = bridge.CallStatic<bool>(
            "isWeChatInstalled"
        );

        Debug.Log($"WeChat Installed: {installed}");

        int apiVersion = bridge.CallStatic<int>(
            "getWeChatSupportAPI"
        );

        Debug.Log($"WeChat API Version: {apiVersion}");

#endif
    }
}
