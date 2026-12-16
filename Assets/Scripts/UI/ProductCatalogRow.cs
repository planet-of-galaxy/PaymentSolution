using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ProductCatalogRow : MonoBehaviour
{
    [SerializeField] private Text productTitle;
    [SerializeField] private Text price;

    public void SetProduct(string title, string localizedPrice)
    {
        productTitle.text = title;
        price.text = localizedPrice;
    }
}
