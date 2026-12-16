using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public abstract class PaymentProvider : IPaymentProvider
{
    private Task initialization;

    protected PaymentProvider(PaymentChannel channel)
    {
        Channel = channel;
    }

    public PaymentChannel Channel { get; }
    public bool IsInitialized => !IsDisposed && initialization?.Status == TaskStatus.RanToCompletion;
    public bool IsAvailable => !IsDisposed && IsSupported;
    protected bool IsDisposed { get; private set; }
    protected abstract bool IsSupported { get; }

    public event Action<PaymentResult> OnPaymentUpdated;

    public Task InitializeAsync()
    {
        ThrowIfDisposed();
        if (!IsAvailable)
            throw new NotSupportedException($"{Channel} is unavailable.");

        if (initialization == null || initialization.IsFaulted || initialization.IsCanceled)
        {
            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            initialization = completion.Task;
            _ = CompleteInitializationAsync(completion);
        }

        return initialization;
    }

    private async Task CompleteInitializationAsync(TaskCompletionSource<bool> completion)
    {
        try
        {
            await InitializeCoreAsync();
            ThrowIfDisposed();
            completion.SetResult(true);
        }
        catch (OperationCanceledException)
        {
            completion.SetCanceled();
        }
        catch (Exception exception)
        {
            completion.SetException(exception);
        }
    }

    public async Task<IReadOnlyList<PaymentProduct>> GetProductsAsync(IReadOnlyList<string> productIds)
    {
        if (productIds == null)
            throw new ArgumentNullException(nameof(productIds));

        await InitializeAsync();
        ThrowIfDisposed();
        return await GetProductsCoreAsync(productIds);
    }

    public async Task PurchaseAsync(PaymentRequest request)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        await InitializeAsync();
        ThrowIfDisposed();
        await PurchaseCoreAsync(request);
    }

    public async Task RecoverPurchasesAsync()
    {
        await InitializeAsync();
        ThrowIfDisposed();
        await RecoverPurchasesCoreAsync();
    }

    public void Dispose()
    {
        if (IsDisposed)
            return;

        IsDisposed = true;
        OnPaymentUpdated = null;
        DisposeCore();
    }

    protected abstract Task InitializeCoreAsync();
    protected abstract Task<IReadOnlyList<PaymentProduct>> GetProductsCoreAsync(IReadOnlyList<string> productIds);
    protected abstract Task PurchaseCoreAsync(PaymentRequest request);
    protected abstract Task RecoverPurchasesCoreAsync();
    protected abstract void DisposeCore();

    protected void ThrowIfDisposed()
    {
        if (IsDisposed)
            throw new ObjectDisposedException(GetType().Name);
    }

    protected void Publish(PaymentResult result)
    {
        NotifySubscribers(OnPaymentUpdated, result);
    }

    internal static void NotifySubscribers(Action<PaymentResult> handlers, PaymentResult result)
    {
        if (handlers == null)
            return;

        foreach (Action<PaymentResult> handler in handlers.GetInvocationList())
        {
            try
            {
                handler(result);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}
