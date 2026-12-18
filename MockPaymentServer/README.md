# MockPaymentServer

在 Unity 项目根目录运行以下命令。服务使用 Node.js 标准库，默认监听 `http://127.0.0.1:8787`，可通过环境变量 `PORT` 调整端口。

```powershell
node .\MockPaymentServer\server.mjs
```

商品为固定样例，订单和积分仅保存在内存中。新用户有 0 积分，重启会清空订单和余额。省略 `userId` 时使用 `mock-user`。金额字段 `priceCents` 以分为单位，币种是 `CNY`。

启动服务后，在 Unity 中运行 `Assets/Scenes/Payment.unity`，选择套餐，再点击「模拟支付」。界面会根据订单状态显示支付结果。服务默认模拟成功，可在启动前设置 `$env:MOCK_PAYMENT_RESULT = 'failed'` 或 `'cancelled'` 来验证失败和取消。要恢复默认行为，运行 `Remove-Item Env:MOCK_PAYMENT_RESULT` 后重启服务。

| 方法 | 路径 | 请求参数 | 成功响应 |
| --- | --- | --- | --- |
| GET | `/payment/products` | 无 | `200`，商品数组，每项含 `productId`、`name`、`credits`、`priceCents`、`currency` |
| GET | `/payment/channels` | 无 | `200`，可用支付方式数组 `["mock"]` |
| POST | `/payment/orders` | JSON `productId`、可选 `userId` 和 `channel`（`mock`） | `201`，新订单，状态为 `pending` |
| GET | `/payment/orders/{orderId}` | 路径中的 `orderId` | `200`，当前订单 |
| POST | `/mock/payment/pay` | JSON `orderId` | `200`，按服务配置结算后的订单 |
| POST | `/mock/payment/complete` | JSON `orderId`、`result` | `200`，结算后的订单 |
| GET | `/user/balance` | 可选查询参数 `userId` | `200`，`userId` 和 `balance` |
| POST | `/user/credits/consume` | JSON `credits`（正整数）、可选 `userId` | `200`，扣减后的 `userId` 和 `balance` |

订单包含 `orderId`、`userId`、`productId`、`credits`、`priceCents`、`currency` 和 `status`。支付结果 `success` 将订单变为 `paid` 并发放积分。`failed` 和 `cancelled` 对应同名状态，积分余额保持原值。重复提交同一结果返回当前订单。尝试修改已结算的结果或扣减超过余额的积分返回 `409`。无效参数返回 `400`，商品或订单不存在返回 `404`。错误响应格式为 `{"error":{"code":"错误码","message":"错误说明"}}`。

如需联调 Android 微信支付，在场景的 `PaymentPanel` 配置支持微信支付的服务地址和微信 App ID。该服务需在渠道数组中返回 `"wechat"`，为 `channel: "wechat"` 的下单请求返回订单及 `weChat` 对象，其中包含 `partnerId`、`prepayId`、`nonceStr`、`timeStamp` 和 `sign`。服务完成微信支付核验后，通过订单查询接口返回最终状态。

服务启动后，在另一个 PowerShell 窗口发起一笔购买并消费积分。

```powershell
$base = 'http://127.0.0.1:8787'
Invoke-RestMethod "$base/payment/products"

$order = Invoke-RestMethod "$base/payment/orders" -Method Post -ContentType 'application/json' `
    -Body (@{ productId = 'credits_100'; userId = 'demo' } | ConvertTo-Json)
Invoke-RestMethod "$base/mock/payment/complete" -Method Post -ContentType 'application/json' `
    -Body (@{ orderId = $order.orderId; result = 'success' } | ConvertTo-Json)
Invoke-RestMethod "$base/payment/orders/$($order.orderId)"
Invoke-RestMethod "$base/user/balance?userId=demo"
Invoke-RestMethod "$base/user/credits/consume" -Method Post -ContentType 'application/json' `
    -Body (@{ userId = 'demo'; credits = 30 } | ConvertTo-Json)
```
