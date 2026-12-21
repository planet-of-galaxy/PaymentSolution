import { randomUUID } from 'node:crypto';
import { createServer } from 'node:http';

const host = '127.0.0.1';
const port = Number(process.env.PORT ?? 8787);
const maxBodyBytes = 16 * 1024;
const paymentChannel = process.env.MOCK_PAYMENT_CHANNEL ?? 'mock';
if (paymentChannel !== 'mock' && paymentChannel !== 'wechat_test') {
  throw new Error('MOCK_PAYMENT_CHANNEL must be mock or wechat_test.');
}

const products = new Map([
  ['credits_100', { productId: 'credits_100', name: '100 积分', credits: 100, priceCents: 100, currency: 'CNY' }],
  ['credits_500', { productId: 'credits_500', name: '500 积分', credits: 500, priceCents: 500, currency: 'CNY' }],
]);
const orders = new Map();
const balances = new Map();
const resultStatuses = new Map([
  ['success', 'paid'],
  ['failed', 'failed'],
  ['cancelled', 'cancelled'],
]);
const mockPaymentResult = process.env.MOCK_PAYMENT_RESULT ?? 'success';
if (!resultStatuses.has(mockPaymentResult)) {
  throw new Error('MOCK_PAYMENT_RESULT must be success, failed, or cancelled.');
}

class ApiError extends Error {
  constructor(status, code, message) {
    super(message);
    this.status = status;
    this.code = code;
  }
}

function sendJson(response, status, data) {
  response.writeHead(status, { 'Content-Type': 'application/json; charset=utf-8' });
  response.end(JSON.stringify(data));
}

async function readJson(request) {
  const chunks = [];
  let size = 0;
  for await (const chunk of request) {
    size += chunk.length;
    if (size <= maxBodyBytes) {
      chunks.push(chunk);
    }
  }
  if (size > maxBodyBytes) {
    throw new ApiError(413, 'body_too_large', 'Request body must be at most 16 KiB.');
  }

  let data;
  try {
    data = JSON.parse(Buffer.concat(chunks).toString('utf8'));
  } catch {
    throw new ApiError(400, 'invalid_json', 'Request body must be valid JSON.');
  }
  if (!data || typeof data !== 'object' || Array.isArray(data)) {
    throw new ApiError(400, 'invalid_json', 'Request body must be a JSON object.');
  }
  return data;
}

function requiredString(value, field) {
  if (typeof value !== 'string' || value.trim().length === 0) {
    throw new ApiError(400, 'invalid_field', `${field} must be a non-empty string.`);
  }
  return value.trim();
}

function userIdOrDefault(value = 'mock-user') {
  return requiredString(value, 'userId');
}

function getOrder(orderId) {
  const order = orders.get(orderId);
  if (!order) {
    throw new ApiError(404, 'order_not_found', 'Order does not exist.');
  }
  return order;
}

function createOrder({ productId, userId, channel = paymentChannel }) {
  if (channel !== paymentChannel) {
    throw new ApiError(400, 'unsupported_channel', 'The payment channel is unavailable.');
  }
  const product = products.get(requiredString(productId, 'productId'));
  if (!product) {
    throw new ApiError(404, 'product_not_found', 'Product does not exist.');
  }

  const order = {
    orderId: randomUUID(),
    userId: userIdOrDefault(userId),
    productId: product.productId,
    credits: product.credits,
    priceCents: product.priceCents,
    currency: product.currency,
    status: 'pending',
  };
  orders.set(order.orderId, order);
  if (channel === 'wechat_test') {
    return {
      ...order,
      weChat: {
        partnerId: 'mock-partner',
        prepayId: `mock-${order.orderId}`,
        nonceStr: randomUUID().replaceAll('-', ''),
        timeStamp: String(Math.floor(Date.now() / 1000)),
        sign: 'mock-signature',
      },
    };
  }
  return order;
}

function completePayment({ orderId, result }) {
  const order = getOrder(requiredString(orderId, 'orderId'));
  const status = resultStatuses.get(result);
  if (!status) {
    throw new ApiError(400, 'invalid_result', 'result must be success, failed, or cancelled.');
  }
  if (paymentChannel === 'wechat_test' && status === 'paid') {
    throw new ApiError(409, 'test_order_cannot_be_paid', 'WeChat test orders cannot be paid.');
  }
  if (order.status === status) {
    return order;
  }
  if (order.status !== 'pending') {
    throw new ApiError(409, 'order_already_completed', 'Order already has a different payment result.');
  }

  if (status === 'paid') {
    const balance = balances.get(order.userId) ?? 0;
    balances.set(order.userId, balance + order.credits);
  }
  order.status = status;
  return order;
}

function getBalance(userId) {
  return { userId, balance: balances.get(userId) ?? 0 };
}

function consumeCredits({ userId, credits }) {
  const account = getBalance(userIdOrDefault(userId));
  if (!Number.isSafeInteger(credits) || credits <= 0) {
    throw new ApiError(400, 'invalid_credits', 'credits must be a positive integer.');
  }
  if (credits > account.balance) {
    throw new ApiError(409, 'insufficient_credits', 'User does not have enough credits.');
  }

  account.balance -= credits;
  balances.set(account.userId, account.balance);
  return account;
}

const server = createServer(async (request, response) => {
  try {
    const { pathname, searchParams } = new URL(request.url, `http://${host}`);

    switch (`${request.method} ${pathname}`) {
      case 'GET /payment/products':
        return sendJson(response, 200, [...products.values()]);
      case 'GET /payment/channels':
        return sendJson(response, 200, [paymentChannel]);
      case 'POST /payment/orders':
        return sendJson(response, 201, createOrder(await readJson(request)));
      case 'POST /mock/payment/pay': {
        if (paymentChannel !== 'mock') {
          throw new ApiError(409, 'unsupported_channel', 'The order must be attempted through the WeChat SDK.');
        }
        const { orderId } = await readJson(request);
        return sendJson(response, 200, completePayment({ orderId, result: mockPaymentResult }));
      }
      case 'POST /mock/payment/complete':
        return sendJson(response, 200, completePayment(await readJson(request)));
      case 'GET /user/balance':
        return sendJson(response, 200, getBalance(userIdOrDefault(searchParams.get('userId') ?? undefined)));
      case 'POST /user/credits/consume':
        return sendJson(response, 200, consumeCredits(await readJson(request)));
    }

    const orderPath = /^\/payment\/orders\/([^/]+)$/.exec(pathname);
    if (request.method === 'GET' && orderPath) {
      return sendJson(response, 200, getOrder(orderPath[1]));
    }
    throw new ApiError(404, 'route_not_found', 'API route does not exist.');
  } catch (error) {
    if (response.destroyed) {
      return;
    }
    if (error instanceof ApiError) {
      return sendJson(response, error.status, { error: { code: error.code, message: error.message } });
    }
    console.error(error);
    sendJson(response, 500, { error: { code: 'internal_error', message: 'Unexpected server error.' } });
  }
});

server.listen(port, host, () => {
  console.log(`MockPaymentServer listening on http://${host}:${server.address().port}`);
});
