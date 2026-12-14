using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public sealed class PaymentPanel : MonoBehaviour
{
    [SerializeField] private UnityEvent onWeChatPayRequested = new UnityEvent();
    [SerializeField] private UnityEvent onAlipayRequested = new UnityEvent();

    public UnityEvent WeChatPayRequested => onWeChatPayRequested;
    public UnityEvent AlipayRequested => onAlipayRequested;

    public void OnWeChatPayClicked()
    {
        onWeChatPayRequested.Invoke();
    }

    public void OnAlipayClicked()
    {
        onAlipayRequested.Invoke();
    }
}
