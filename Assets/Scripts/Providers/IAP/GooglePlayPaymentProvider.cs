using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

public sealed class GooglePlayPaymentProvider : UnityIAPPaymentProvider
{
    public GooglePlayPaymentProvider(IEnumerable<ProductDefinition> catalog)
        : base(PaymentChannel.GooglePlay, catalog)
    {
    }

    protected override bool IsStorePlatform => Application.platform == RuntimePlatform.Android;

    protected override StandardPurchasingModule GetPurchasingModule()
    {
        return StandardPurchasingModule.Instance(AppStore.GooglePlay);
    }

    protected override void ConfigureStore(ConfigurationBuilder builder)
    {
        builder.Configure<IGooglePlayConfiguration>().SetDeferredPurchaseListener(HandleDeferredPurchase);
    }

    protected override void RestoreTransactions(IExtensionProvider provider, Action<bool, string> completed)
    {
        provider.GetExtension<IGooglePlayStoreExtensions>().RestoreTransactions(completed);
    }
}
