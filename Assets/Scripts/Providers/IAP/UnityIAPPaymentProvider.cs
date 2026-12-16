using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

public abstract class UnityIAPPaymentProvider : PaymentProvider, IAPPaymentProvider, IDetailedStoreListener
{
    private readonly ProductDefinition[] catalog;
    private readonly Dictionary<string, (Product Product, PaymentResult Result)> pendingPurchases = new();
    private TaskCompletionSource<bool> initialization;
    private TaskCompletionSource<bool> recovery;
    private IStoreController controller;
    private IExtensionProvider extensions;

    protected UnityIAPPaymentProvider(PaymentChannel channel, IEnumerable<ProductDefinition> catalog)
        : base(channel)
    {
        this.catalog = (catalog ?? throw new ArgumentNullException(nameof(catalog))).ToArray();
    }

    protected override bool IsSupported => catalog.Length > 0 && IsStorePlatform;
    protected abstract bool IsStorePlatform { get; }

    protected abstract StandardPurchasingModule GetPurchasingModule();
    protected virtual void ConfigureStore(ConfigurationBuilder builder) { }
    protected virtual void ConfigureExtensions(IExtensionProvider provider) { }
    protected abstract void RestoreTransactions(IExtensionProvider provider, Action<bool, string> completed);

    protected override Task InitializeCoreAsync()
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        initialization = completion;
        try
        {
            var builder = ConfigurationBuilder.Instance(GetPurchasingModule());
            builder.AddProducts(catalog);
            ConfigureStore(builder);
            UnityPurchasing.Initialize(this, builder);
        }
        catch (Exception exception)
        {
            initialization = null;
            completion.TrySetException(exception);
        }

        return completion.Task;
    }

    protected override Task<IReadOnlyList<PaymentProduct>> GetProductsCoreAsync(IReadOnlyList<string> productIds)
    {
        var products = new List<PaymentProduct>();
        foreach (var id in productIds)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Product IDs cannot be empty.", nameof(productIds));

            var product = controller.products.WithID(id);
            if (product == null || !product.availableToPurchase)
                continue;

            var metadata = product.metadata;
            products.Add(new PaymentProduct(product.definition.id, metadata.localizedTitle,
                metadata.localizedDescription, metadata.localizedPriceString, metadata.isoCurrencyCode));
        }

        return Task.FromResult<IReadOnlyList<PaymentProduct>>(products);
    }

    protected override Task PurchaseCoreAsync(PaymentRequest request)
    {
        var product = controller.products.WithID(request.ProductId);
        if (product == null || !product.availableToPurchase)
            throw new InvalidOperationException($"Product '{request.ProductId}' is unavailable on {Channel}.");

        if (pendingPurchases.Values.Any(purchase => purchase.Result.ProductId == request.ProductId))
            throw new InvalidOperationException($"Product '{request.ProductId}' has a transaction awaiting confirmation.");

        controller.InitiatePurchase(product);
        return Task.CompletedTask;
    }

    protected override Task RecoverPurchasesCoreAsync()
    {
        if (recovery != null)
            return recovery.Task;

        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        recovery = completion;
        try
        {
            foreach (var purchase in pendingPurchases.Values.ToArray())
                Publish(purchase.Result);

            ThrowIfDisposed();
            RestoreTransactions(extensions, (success, error) =>
            {
                if (recovery != completion)
                    return;

                recovery = null;
                if (success)
                    completion.TrySetResult(true);
                else
                    completion.TrySetException(new InvalidOperationException($"{Channel} recovery failed. {error}"));
            });
        }
        catch (Exception exception)
        {
            if (recovery == completion)
                recovery = null;
            completion.TrySetException(exception);
        }

        return completion.Task;
    }

    public async Task ConfirmPurchaseAsync(string transactionId)
    {
        if (string.IsNullOrWhiteSpace(transactionId))
            throw new ArgumentException("A transaction ID is required.", nameof(transactionId));

        await InitializeAsync();
        ThrowIfDisposed();
        if (!pendingPurchases.TryGetValue(transactionId, out var purchase) ||
            purchase.Product.transactionID != transactionId)
        {
            throw new InvalidOperationException($"Transaction '{transactionId}' is not awaiting confirmation.");
        }

        controller.ConfirmPendingPurchase(purchase.Product);
        pendingPurchases.Remove(transactionId);
    }

    protected override void DisposeCore()
    {
        initialization?.TrySetCanceled();
        recovery?.TrySetCanceled();
        initialization = null;
        recovery = null;
        controller = null;
        extensions = null;
        pendingPurchases.Clear();
    }

    void IStoreListener.OnInitialized(IStoreController storeController, IExtensionProvider extensionProvider)
    {
        if (initialization == null)
            return;

        var completion = initialization;
        initialization = null;
        try
        {
            ConfigureExtensions(extensionProvider);
            controller = storeController;
            extensions = extensionProvider;
            completion.TrySetResult(true);
        }
        catch (Exception exception)
        {
            completion.TrySetException(exception);
        }
    }

    void IStoreListener.OnInitializeFailed(InitializationFailureReason error)
    {
        HandleInitializationFailure(error, null);
    }

    void IStoreListener.OnInitializeFailed(InitializationFailureReason error, string message)
    {
        HandleInitializationFailure(error, message);
    }

    private void HandleInitializationFailure(InitializationFailureReason error, string message)
    {
        var completion = initialization;
        initialization = null;
        completion?.TrySetException(new InvalidOperationException($"{Channel} initialization failed. {error} {message}"));
    }

    PurchaseProcessingResult IStoreListener.ProcessPurchase(PurchaseEventArgs purchaseEvent)
    {
        if (IsDisposed)
            return PurchaseProcessingResult.Pending;

        var product = purchaseEvent.purchasedProduct;
        var transactionId = product.transactionID;
        if (string.IsNullOrEmpty(transactionId) || string.IsNullOrEmpty(product.receipt))
            return PurchaseProcessingResult.Pending;

        var result = new PaymentResult(Channel, PaymentStatus.Submitted, product.definition.id,
            transactionId: transactionId, verificationData: product.receipt);
        var alreadyReported = pendingPurchases.ContainsKey(transactionId);
        pendingPurchases[transactionId] = (product, result);
        if (!alreadyReported)
            Publish(result);

        return PurchaseProcessingResult.Pending;
    }

    protected void HandleDeferredPurchase(Product product)
    {
        Publish(new PaymentResult(Channel, PaymentStatus.Pending, product.definition.id));
    }

    void IStoreListener.OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
    {
        HandlePurchaseFailure(product, failureReason, null);
    }

    void IDetailedStoreListener.OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
    {
        HandlePurchaseFailure(product, failureDescription.reason, failureDescription.message);
    }

    private void HandlePurchaseFailure(Product product, PurchaseFailureReason reason, string message)
    {
        var status = reason == PurchaseFailureReason.UserCancelled
            ? PaymentStatus.Cancelled
            : PaymentStatus.Failed;
        Publish(new PaymentResult(Channel, status, product?.definition.id, errorMessage: message ?? reason.ToString()));
    }
}
