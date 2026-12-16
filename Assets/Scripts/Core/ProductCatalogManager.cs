using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>在 Unity 主线程从服务器获取商品目录。</summary>
public sealed class ProductCatalogManager
{
    public const string DefaultProductsUrl = "http://127.0.0.1:8080/api/products";

    private const int RequestTimeoutSeconds = 10;
    private readonly string productsUrl;

    public ProductCatalogManager(string productsUrl = DefaultProductsUrl)
    {
        if (string.IsNullOrWhiteSpace(productsUrl))
            throw new ArgumentException("A products URL is required.", nameof(productsUrl));

        this.productsUrl = productsUrl;
    }

    public async Task<IReadOnlyList<CatalogProduct>> GetProductsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var request = UnityWebRequest.Get(productsUrl);
        request.timeout = RequestTimeoutSeconds;
        await WaitForRequestAsync(request.SendWebRequest(), cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        if (request.result != UnityWebRequest.Result.Success)
            throw new InvalidOperationException($"Product request failed: {request.error}");

        var catalog = JsonUtility.FromJson<CatalogResponse>(request.downloadHandler.text);
        if (catalog?.products == null || Array.Exists(catalog.products, HasMissingDisplayFields))
            throw new InvalidOperationException("Invalid products response.");

        return Array.AsReadOnly(catalog.products);
    }

    private static async Task WaitForRequestAsync(AsyncOperation operation, CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Complete(AsyncOperation _) => completion.TrySetResult(true);

        operation.completed += Complete;
        try
        {
            using var cancellation = cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
            await completion.Task;
        }
        finally
        {
            operation.completed -= Complete;
        }
    }

    private static bool HasMissingDisplayFields(CatalogProduct product)
    {
        return product == null || string.IsNullOrWhiteSpace(product.Title) ||
            string.IsNullOrWhiteSpace(product.LocalizedPrice);
    }

    [Serializable]
    private sealed class CatalogResponse
    {
        public CatalogProduct[] products = null;
    }
}

[Serializable]
public sealed class CatalogProduct
{
    [SerializeField] private string id;
    [SerializeField] private string title;
    [SerializeField] private int points;
    [SerializeField] private int priceInCents;
    [SerializeField] private string localizedPrice;
    [SerializeField] private string currencyCode;

    public string Id => id;
    public string Title => title;
    public int Points => points;
    public int PriceInCents => priceInCents;
    public string LocalizedPrice => localizedPrice;
    public string CurrencyCode => currencyCode;
}
