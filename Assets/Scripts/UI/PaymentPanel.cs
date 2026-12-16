using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public sealed class PaymentPanel : MonoBehaviour
{
    [SerializeField] private UnityEvent onWeChatPayRequested = new UnityEvent();
    [SerializeField] private UnityEvent onAlipayRequested = new UnityEvent();
    [SerializeField] private UnityEvent onGooglePlayBillingRequested = new UnityEvent();
    [SerializeField] private UnityEvent onPaddleRequested = new UnityEvent();
    [SerializeField] private UnityEvent onPayPalRequested = new UnityEvent();
    [SerializeField] private UnityEvent onStripeRequested = new UnityEvent();
    [SerializeField] private UnityEvent onAppleIAPRequested = new UnityEvent();

    public UnityEvent WeChatPayRequested => onWeChatPayRequested;
    public UnityEvent AlipayRequested => onAlipayRequested;
    public UnityEvent GooglePlayBillingRequested => onGooglePlayBillingRequested;
    public UnityEvent PaddleRequested => onPaddleRequested;
    public UnityEvent PayPalRequested => onPayPalRequested;
    public UnityEvent StripeRequested => onStripeRequested;
    public UnityEvent AppleIAPRequested => onAppleIAPRequested;

    public void OnWeChatPayClicked()
    {
        onWeChatPayRequested.Invoke();
    }

    public void OnAlipayClicked()
    {
        onAlipayRequested.Invoke();
    }

    public void OnGooglePlayBillingClicked()
    {
        onGooglePlayBillingRequested.Invoke();
    }

    public void OnPaddleClicked()
    {
        onPaddleRequested.Invoke();
    }

    public void OnPayPalClicked()
    {
        onPayPalRequested.Invoke();
    }

    public void OnStripeClicked()
    {
        onStripeRequested.Invoke();
    }

    public void OnAppleIAPClicked()
    {
        onAppleIAPRequested.Invoke();
    }
}
