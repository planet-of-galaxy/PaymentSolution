using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ProductCatalogView : MonoBehaviour
{
    [SerializeField] private string productsUrl = ProductCatalogManager.DefaultProductsUrl;
    [SerializeField] private RectTransform content;
    [SerializeField] private ProductCatalogRow rowTemplate;
    [SerializeField] private Text status;

    private CancellationTokenSource loadCancellation;

    private async void OnEnable()
    {
        loadCancellation = new CancellationTokenSource();
        CancellationToken cancellationToken = loadCancellation.Token;
        SetStatus("正在加载商品…");

        IReadOnlyList<CatalogProduct> products;
        try
        {
            var manager = new ProductCatalogManager(productsUrl);
            products = await manager.GetProductsAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                SetStatus("商品加载失败，请确认本地服务已启动");
                Debug.LogWarning($"Failed to load products from {productsUrl}: {exception.Message}", this);
            }
            return;
        }

        if (cancellationToken.IsCancellationRequested)
            return;

        foreach (CatalogProduct product in products)
        {
            ProductCatalogRow row = Instantiate(rowTemplate, content);
            row.SetProduct(product.Title, product.LocalizedPrice);
            row.gameObject.SetActive(true);
        }

        SetStatus(products.Count == 0 ? "暂无商品" : null);
    }

    private void OnDisable()
    {
        loadCancellation?.Cancel();
        loadCancellation?.Dispose();
        loadCancellation = null;

        foreach (Transform row in content)
        {
            row.gameObject.SetActive(false);
            Destroy(row.gameObject);
        }
    }

    private void SetStatus(string message)
    {
        status.text = message;
        status.gameObject.SetActive(message != null);
    }

}
