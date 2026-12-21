using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public sealed class PaymentPanel : MonoBehaviour
{
    [SerializeField] private string serverUrl = PaymentRequester.BaseUrl;
    [SerializeField] private string weChatAppId;

    private static readonly Color CardColor = new Color32(36, 53, 65, 255);
    private static readonly Color TextColor = new Color32(240, 246, 249, 255);
    private static readonly Color MutedColor = new Color32(183, 204, 216, 255);
    private static readonly Color SuccessColor = new Color32(131, 225, 179, 255);
    private static readonly Color ErrorColor = new Color32(255, 172, 160, 255);

    private readonly CancellationTokenSource lifetime = new();
    private CancellationTokenSource channelRequest;
    private TaskCompletionSource<bool> mockCheckoutDecision;
    private Uri serverUri;
    private string pendingOrderId;
    private PaymentChannel pendingChannel;
    private PaymentResult pendingWeChatTestResult;
    private bool cancelMockOrder;
    private bool checkingOut;

    private Font font;
    private RectTransform products;
    private CanvasGroup productControls;
    private Text status;
    private Button retryCatalog;
    private Button checkResult;

    private RectTransform menu;
    private Text menuTitle;
    private Text menuStatus;
    private RectTransform channels;
    private Text menuCloseLabel;

    private void Awake()
    {
        BuildView();
    }

    private void Start()
    {
        _ = LoadProductsAsync();
    }

    private void OnDestroy()
    {
        lifetime.Cancel();
        lifetime.Dispose();
        if (font != null)
        {
            Destroy(font);
        }
    }

    private async Task LoadProductsAsync()
    {
        var token = lifetime.Token;
        retryCatalog.gameObject.SetActive(false);
        productControls.interactable = false;
        SetStatus("正在加载套餐…", MutedColor);

        try
        {
            if (!Uri.TryCreate(serverUrl?.Trim().TrimEnd('/') + "/", UriKind.Absolute, out serverUri)
                || (serverUri.Scheme != Uri.UriSchemeHttp && serverUri.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException("Invalid payment server URL.");
            }

            var catalog = await PaymentRequester.GetProductsAsync(token, serverUri);
            token.ThrowIfCancellationRequested();
            ClearChildren(products);
            foreach (var product in catalog)
            {
                if (product == null || string.IsNullOrWhiteSpace(product.ProductId))
                {
                    continue;
                }

                var row = AddButton(products, ProductName(product), () => _ = OpenMenuAsync(product), 62);
                var name = row.GetComponentInChildren<Text>();
                name.rectTransform.anchorMax = new Vector2(0.60f, 1);
                var price = AddText(row.transform, "Price", FormatPrice(product), 18, TextAnchor.MiddleRight);
                Stretch(price.rectTransform, new Vector2(0.60f, 0), Vector2.one, new Vector2(4, 0), new Vector2(-14, 0));
            }

            var isEmpty = products.childCount == 0;
            SetStatus(isEmpty ? "暂无可购买的套餐。" : "", MutedColor);
            retryCatalog.gameObject.SetActive(isEmpty);
        }
        catch (Exception exception)
        {
            if (!token.IsCancellationRequested)
            {
                Debug.LogWarning($"Could not load the payment catalog: {exception.Message}", this);
                SetStatus("套餐加载失败，请重试。", ErrorColor);
                retryCatalog.gameObject.SetActive(true);
            }
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                UpdateControls();
            }
        }
    }

    private async Task OpenMenuAsync(MockPaymentProduct product)
    {
        if (checkingOut || pendingOrderId != null || menu.gameObject.activeSelf)
        {
            return;
        }

        ClearChildren(channels);
        menuTitle.text = $"支付方式 · {ProductName(product)}";
        SetMenuStatus("正在查询支付方式…");
        menu.gameObject.SetActive(true);
        UpdateControls();

        using var request = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        channelRequest = request;
        var token = request.Token;
        try
        {
            var offeredChannels = await PaymentRequester.GetChannelsAsync(token, serverUri);
            var availableChannels = new HashSet<PaymentChannel>();
            bool? weChatAvailable = null;
            foreach (var offeredChannel in offeredChannels)
            {
                token.ThrowIfCancellationRequested();
                PaymentChannel? channel = offeredChannel?.ToLowerInvariant() switch
                {
                    "mock" => PaymentChannel.Mock,
                    "wechat" => PaymentChannel.WeChat,
                    "wechat_test" => PaymentChannel.WeChatTest,
                    _ => null,
                };
                if (channel is PaymentChannel.WeChat or PaymentChannel.WeChatTest)
                {
                    weChatAvailable ??= await IsWeChatAvailableAsync();
                    if (weChatAvailable != true)
                    {
                        continue;
                    }
                }
                if (channel.HasValue)
                {
                    availableChannels.Add(channel.Value);
                }
            }

            token.ThrowIfCancellationRequested();
            foreach (var channel in availableChannels)
            {
                var label = channel switch
                {
                    PaymentChannel.WeChat => "微信支付",
                    PaymentChannel.WeChatTest => "微信支付（联调）",
                    _ => "模拟支付",
                };
                AddButton(channels, label, () => _ = StartPaymentAsync(product, channel));
            }

            if (availableChannels.Count != 0)
            {
                SetMenuStatus("");
            }
            else
            {
                SetMenuStatus(weChatAvailable == false
                    ? "微信支付不可用。请在 Android 真机安装微信并配置微信 App ID。"
                    : "当前没有可用的支付方式。");
            }
        }
        catch (Exception exception)
        {
            if (!token.IsCancellationRequested)
            {
                Debug.LogWarning($"Could not load payment channels: {exception.Message}", this);
                SetMenuStatus("支付方式加载失败，请关闭后重试。");
            }
        }
        finally
        {
            if (channelRequest == request)
            {
                channelRequest = null;
            }
        }
    }

    private async Task<bool> IsWeChatAvailableAsync()
    {
        if (Application.platform != RuntimePlatform.Android || string.IsNullOrWhiteSpace(weChatAppId))
        {
            return false;
        }

        try
        {
            var manager = PaymentManager.Instance;
            await manager.InitializeAsync(weChatAppId.Trim());
            return manager.GetProvider(PaymentChannel.WeChat)?.IsAvailable == true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"WeChat payment is unavailable: {exception.Message}", this);
            return false;
        }
    }

    private void CloseMenu()
    {
        channelRequest?.Cancel();
        mockCheckoutDecision?.TrySetResult(false);
        menu.gameObject.SetActive(false);
        UpdateControls();
    }

    private async Task StartPaymentAsync(MockPaymentProduct product, PaymentChannel channel)
    {
        if (checkingOut || pendingOrderId != null || !menu.gameObject.activeSelf)
        {
            return;
        }

        checkingOut = true;
        pendingChannel = channel;
        pendingWeChatTestResult = null;
        cancelMockOrder = false;
        CloseMenu();
        SetStatus("正在发起支付…", MutedColor);
        var token = lifetime.Token;

        try
        {
            var order = await PaymentRequester.CreateOrderAsync(
                product.ProductId, cancellationToken: token, channel: channel, serverUri: serverUri);
            token.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(order.OrderId) || order.ProductId != product.ProductId)
            {
                throw new InvalidOperationException("The server returned a mismatched payment order.");
            }

            if (order.Status == "pending" && (order.PriceCents != product.PriceCents || order.Currency != product.Currency))
            {
                SetStatus("套餐价格已更新，请重新加载。", MutedColor);
                retryCatalog.gameObject.SetActive(true);
                return;
            }

            if (order.Status != "pending")
            {
                ShowOrderResult(order);
                return;
            }

            if (channel == PaymentChannel.Mock)
            {
                cancelMockOrder = !await ConfirmMockPaymentAsync(product, order, token);
            }
            else if (channel is PaymentChannel.WeChat or PaymentChannel.WeChatTest)
            {
                var isTest = channel == PaymentChannel.WeChatTest;
                var result = await StartWeChatPaymentAsync(product, order, isTest, token);
                if (isTest)
                {
                    pendingWeChatTestResult = result;
                }
                else if (result.Status is PaymentStatus.Failure or PaymentStatus.Cancelled)
                {
                    ShowWeChatFailure(result);
                    return;
                }
            }

            token.ThrowIfCancellationRequested();
            pendingOrderId = order.OrderId;
            SetStatus("正在确认支付结果…", MutedColor);
            if (channel is PaymentChannel.Mock or PaymentChannel.WeChatTest)
            {
                order = await CompleteMockOrderAsync(order.OrderId, token);
            }
            else
            {
                for (var attempt = 0; attempt < 4 && order.Status == "pending"; attempt++)
                {
                    if (attempt > 0)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(2), token);
                    }
                    order = await PaymentRequester.GetOrderAsync(pendingOrderId, token, serverUri);
                }
            }

            token.ThrowIfCancellationRequested();
            ShowOrderResult(order);
        }
        catch (Exception exception)
        {
            if (!token.IsCancellationRequested)
            {
                Debug.LogWarning($"Could not complete the payment: {exception.Message}", this);
                SetStatus(pendingOrderId == null ? "支付发起失败，请重试。" : "暂时无法确认支付结果，请查询订单。", ErrorColor);
            }
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                checkingOut = false;
                UpdateControls();
            }
        }
    }

    private async Task<bool> ConfirmMockPaymentAsync(
        MockPaymentProduct product, MockPaymentOrder order, CancellationToken token)
    {
        var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        mockCheckoutDecision = decision;
        ClearChildren(channels);
        menuTitle.text = "模拟收银台";
        SetMenuStatus($"{ProductName(product)} · {FormatPrice(order.PriceCents, order.Currency)}");
        menuCloseLabel.text = "取消支付";
        AddButton(channels, "确认模拟支付", () => decision.TrySetResult(true));
        menu.gameObject.SetActive(true);

        try
        {
            using var registration = token.Register(() => decision.TrySetCanceled(token));
            return await decision.Task;
        }
        finally
        {
            mockCheckoutDecision = null;
            if (!token.IsCancellationRequested)
            {
                menuCloseLabel.text = "关闭";
                CloseMenu();
            }
        }
    }

    private async Task<PaymentResult> StartWeChatPaymentAsync(
        MockPaymentProduct product, MockPaymentOrder order, bool isTest, CancellationToken token)
    {
        var parameters = order.WeChat;
        if (parameters == null || !parameters.IsComplete)
        {
            throw new InvalidOperationException("The server did not provide the WeChat payment parameters.");
        }

        var purchaseProduct = new PaymentProduct(order.ProductId, ProductName(product), null, order.PriceCents / 100m);
        var request = new WeChatPaymentRequest(purchaseProduct, order.UserId, order.OrderId)
        {
            PartnerId = parameters.PartnerId,
            PrepayId = parameters.PrepayId,
            NonceStr = parameters.NonceStr,
            TimeStamp = parameters.TimeStamp,
            Sign = parameters.Sign,
        };

        using var callbackTimeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        callbackTimeout.CancelAfter(isTest ? TimeSpan.FromSeconds(30) : TimeSpan.FromMinutes(3));
        SetStatus(isTest ? "正在发起微信联调…" : "请在微信中完成支付…", MutedColor);
        try
        {
            var result = await PaymentManager.Instance.PurchaseAsync(request, callbackTimeout.Token);
            token.ThrowIfCancellationRequested();
            return result;
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return new PaymentResult(PaymentStatus.Unknown, "WeChat did not return a result in time.",
                order.OrderId, PaymentChannel.WeChat, "callback_timeout");
        }
        catch (Exception exception) when (isTest && !token.IsCancellationRequested)
        {
            Debug.LogWarning($"Could not start the WeChat test payment: {exception.Message}", this);
            return new PaymentResult(PaymentStatus.Failure, exception.Message,
                order.OrderId, PaymentChannel.WeChat, "send_rejected");
        }
    }

    private Task<MockPaymentOrder> CompleteMockOrderAsync(string orderId, CancellationToken token)
    {
        if (pendingChannel == PaymentChannel.WeChatTest)
        {
            var outcome = pendingWeChatTestResult.Status == PaymentStatus.Cancelled
                ? PaymentStatus.Cancelled
                : PaymentStatus.Failure;
            return PaymentRequester.CompletePaymentAsync(orderId, outcome, token, serverUri);
        }
        if (cancelMockOrder)
        {
            return PaymentRequester.CompletePaymentAsync(orderId, PaymentStatus.Cancelled, token, serverUri);
        }

        return PaymentRequester.PayMockOrderAsync(orderId, token, serverUri);
    }

    private async Task CheckPaymentAsync()
    {
        if (checkingOut || pendingOrderId == null)
        {
            return;
        }

        checkingOut = true;
        UpdateControls();
        SetStatus("正在查询支付结果…", MutedColor);
        var token = lifetime.Token;

        try
        {
            var order = await PaymentRequester.GetOrderAsync(pendingOrderId, token, serverUri);
            if (order.Status == "pending" && (pendingChannel is PaymentChannel.Mock or PaymentChannel.WeChatTest))
            {
                order = await CompleteMockOrderAsync(pendingOrderId, token);
            }

            token.ThrowIfCancellationRequested();
            ShowOrderResult(order);
        }
        catch (Exception exception)
        {
            if (!token.IsCancellationRequested)
            {
                Debug.LogWarning($"Could not check the payment: {exception.Message}", this);
                if (exception is PaymentRequestException requestError && requestError.StatusCode == HttpStatusCode.NotFound)
                {
                    pendingOrderId = null;
                    SetStatus("订单已无法查询。", ErrorColor);
                }
                else
                {
                    SetStatus("暂时无法确认支付结果，请稍后再查询。", ErrorColor);
                }
            }
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                checkingOut = false;
                UpdateControls();
            }
        }
    }

    private void ShowOrderResult(MockPaymentOrder order)
    {
        if (pendingOrderId != null && order.OrderId != pendingOrderId)
        {
            throw new InvalidOperationException("The server returned a different order.");
        }

        switch (order.Status)
        {
            case "paid":
                pendingOrderId = null;
                SetStatus($"支付成功，已到账 {order.Credits} 积分。", SuccessColor);
                break;
            case "failed":
                pendingOrderId = null;
                ShowWeChatFailure(pendingWeChatTestResult);
                break;
            case "cancelled":
                pendingOrderId = null;
                SetStatus("支付已取消。", MutedColor);
                break;
            default:
                pendingOrderId = order.OrderId;
                SetStatus("支付结果待确认，请查询订单。", MutedColor);
                break;
        }
    }

    private void ShowWeChatFailure(PaymentResult result)
    {
        if (result?.Status == PaymentStatus.Cancelled)
        {
            SetStatus("支付已取消。", MutedColor);
            return;
        }

        var message = result?.ErrorCode switch
        {
            "send_rejected" => "支付失败，微信 SDK 未能调起支付。",
            "callback_timeout" => "支付失败，微信联调未收到回调。",
            _ => "支付失败，请重试。",
        };
        SetStatus(message, ErrorColor);
    }

    private void UpdateControls()
    {
        productControls.interactable = !checkingOut && pendingOrderId == null && !menu.gameObject.activeSelf
            && !retryCatalog.gameObject.activeSelf;
        checkResult.gameObject.SetActive(pendingOrderId != null);
        checkResult.interactable = !checkingOut;
    }

    private void SetStatus(string message, Color color)
    {
        status.text = message;
        status.color = color;
        status.gameObject.SetActive(message.Length != 0);
    }

    private void SetMenuStatus(string message)
    {
        menuStatus.text = message;
        menuStatus.gameObject.SetActive(message.Length != 0);
    }

    private static string ProductName(MockPaymentProduct product)
    {
        return string.IsNullOrWhiteSpace(product.Name) ? product.ProductId : product.Name;
    }

    private static string FormatPrice(MockPaymentProduct product)
    {
        return FormatPrice(product.PriceCents, product.Currency);
    }

    private static string FormatPrice(long priceCents, string currency)
    {
        var amount = (priceCents / 100m).ToString("0.00", CultureInfo.InvariantCulture);
        return currency == "CNY" ? $"¥{amount}" : $"{amount} {currency}";
    }

    private void BuildView()
    {
        font = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Droid Sans Fallback", "Arial" }, 20);

        var surface = AddSurface(transform, "Catalog", 0.06f, 0.94f);
        var title = AddText(surface, "Title", "积分套餐", 32);
        title.fontStyle = FontStyle.Bold;
        SetHeight(title.gameObject, 48);
        products = AddScrollList(surface, "Products");
        productControls = products.parent.gameObject.AddComponent<CanvasGroup>();
        status = AddText(surface, "Status", "", 20);
        SetHeight(status.gameObject, 52);
        retryCatalog = AddButton(surface, "重新加载", () => _ = LoadProductsAsync());
        retryCatalog.gameObject.SetActive(false);
        checkResult = AddButton(surface, "查询支付结果", () => _ = CheckPaymentAsync());
        checkResult.gameObject.SetActive(false);

        menu = CreateRect(transform, "Payment Methods");
        Stretch(menu, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        menu.gameObject.AddComponent<Image>().color = new Color32(8, 15, 21, 210);
        var dialog = AddSurface(menu, "Dialog", 0.14f, 0.86f);
        dialog.gameObject.AddComponent<Image>().color = new Color32(24, 39, 50, 255);
        var titleLayout = dialog.GetComponent<VerticalLayoutGroup>();
        titleLayout.padding = new RectOffset(16, 16, 12, 12);
        menuTitle = AddText(dialog, "Title", "", 26);
        SetHeight(menuTitle.gameObject, 52);
        menuStatus = AddText(dialog, "Status", "", 18);
        menuStatus.color = MutedColor;
        SetHeight(menuStatus.gameObject, 44);
        channels = AddScrollList(dialog, "Channels");
        menuCloseLabel = AddButton(dialog, "关闭", CloseMenu).GetComponentInChildren<Text>();
        menu.gameObject.SetActive(false);
    }

    private static RectTransform AddSurface(Transform parent, string name, float bottom, float top)
    {
        var bounds = CreateRect(parent, name + " Bounds");
        Stretch(bounds, new Vector2(0, bottom), new Vector2(1, top), Vector2.zero, Vector2.zero);
        var center = bounds.gameObject.AddComponent<HorizontalLayoutGroup>();
        center.padding = new RectOffset(20, 20, 0, 0);
        center.childAlignment = TextAnchor.MiddleCenter;
        center.childControlWidth = true;
        center.childControlHeight = true;
        center.childForceExpandWidth = false;

        var surface = CreateRect(bounds, name);
        surface.gameObject.AddComponent<LayoutElement>().preferredWidth = 540;
        AddVerticalLayout(surface);
        return surface;
    }

    private static RectTransform AddScrollList(Transform parent, string name)
    {
        var container = CreateRect(parent, name);
        container.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
        container.gameObject.AddComponent<Image>().color = Color.clear;
        var scroll = container.gameObject.AddComponent<ScrollRect>();
        container.gameObject.AddComponent<RectMask2D>();

        var content = CreateRect(container, "Content");
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1);
        content.sizeDelta = Vector2.zero;
        content.anchoredPosition = Vector2.zero;
        AddVerticalLayout(content);
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = container;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 48;
        return content;
    }

    private static void AddVerticalLayout(RectTransform target)
    {
        var layout = target.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 8;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
    }

    private Button AddButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick, int height = 48)
    {
        var rect = CreateRect(parent, label);
        SetHeight(rect.gameObject, height);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = CardColor;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);
        var text = AddText(rect, "Label", label, 20);
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 13;
        text.resizeTextMaxSize = 20;
        Stretch(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(14, 0), new Vector2(-14, 0));
        return button;
    }

    private Text AddText(Transform parent, string name, string value, int size, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        var text = CreateRect(parent, name).gameObject.AddComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = TextColor;
        text.alignment = alignment;
        text.supportRichText = false;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform CreateRect(Transform parent, string name)
    {
        var child = new GameObject(name, typeof(RectTransform));
        child.layer = parent.gameObject.layer;
        var rect = (RectTransform)child.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 insetMin, Vector2 insetMax)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = insetMin;
        rect.offsetMax = insetMax;
    }

    private static void SetHeight(GameObject target, int height)
    {
        var layout = target.AddComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;
    }

    private static void ClearChildren(Transform parent)
    {
        while (parent.childCount > 0)
        {
            var child = parent.GetChild(parent.childCount - 1);
            child.gameObject.SetActive(false);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }
    }
}
