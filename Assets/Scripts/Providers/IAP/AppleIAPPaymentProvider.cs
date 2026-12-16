using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

public sealed class AppleIAPPaymentProvider : UnityIAPPaymentProvider
{
    public AppleIAPPaymentProvider(IEnumerable<ProductDefinition> catalog)
        : base(PaymentChannel.AppleIAP, catalog)
    {
    }

    protected override bool IsStorePlatform => Application.platform == RuntimePlatform.IPhonePlayer;

    protected override StandardPurchasingModule GetPurchasingModule()
    {
        return StandardPurchasingModule.Instance();
    }

    protected override void ConfigureExtensions(IExtensionProvider provider)
    {
        provider.GetExtension<IAppleExtensions>().RegisterPurchaseDeferredListener(HandleDeferredPurchase);
    }

    protected override void RestoreTransactions(IExtensionProvider provider, Action<bool, string> completed)
    {
        provider.GetExtension<IAppleExtensions>().RestoreTransactions(completed);
    }
}
