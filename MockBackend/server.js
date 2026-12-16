const { randomUUID } = require('node:crypto');
const http = require('node:http');

const host = '127.0.0.1';
const port = 8080;
const maxOrderBodyBytes = 4096;

const products = [
    { id: 'points_100', points: 100, priceInCents: 1000 },
    { id: 'points_210', points: 210, priceInCents: 2000 },
    { id: 'points_550', points: 550, priceInCents: 5000 },
].map((product) => ({
    ...product,
    title: `${product.points}积分`,
    localizedPrice: `¥${product.priceInCents / 100}`,
    currencyCode: 'CNY',
}));

const orders = new Map();

function sendJson(response, statusCode, body) {
    response.statusCode = statusCode;
    response.end(JSON.stringify(body));
}

function createOrder(request, response) {
    const chunks = [];
    let bodySize = 0;

    request.on('data', (chunk) => {
        if (response.writableEnded) {
            return;
        }

        bodySize += chunk.length;
        if (bodySize > maxOrderBodyBytes) {
            sendJson(response, 413, { error: 'Request body too large' });
            return;
        }

        chunks.push(chunk);
    });

    request.on('end', () => {
        if (response.writableEnded) {
            return;
        }

        let body;
        try {
            body = JSON.parse(Buffer.concat(chunks).toString('utf8'));
        } catch {
            sendJson(response, 400, { error: 'Invalid JSON body' });
            return;
        }

        const productId = body?.productId;
        if (typeof productId !== 'string' || !productId.trim()) {
            sendJson(response, 400, { error: 'productId is required' });
            return;
        }

        const product = products.find((item) => item.id === productId);
        if (!product) {
            sendJson(response, 404, { error: 'Product not found' });
            return;
        }

        const prepayId = `mock_${randomUUID()}`;
        orders.set(prepayId, {
            productId: product.id,
            priceInCents: product.priceInCents,
            currencyCode: product.currencyCode,
        });
        sendJson(response, 201, { prepay_id: prepayId });
    });

    request.on('error', () => response.destroy());
}

const server = http.createServer((request, response) => {
    const [path] = request.url.split('?');
    response.setHeader('Content-Type', 'application/json; charset=utf-8');

    if (path === '/payment/orders') {
        if (request.method !== 'POST') {
            response.setHeader('Allow', 'POST');
            sendJson(response, 405, { error: 'Method not allowed' });
            return;
        }

        createOrder(request, response);
        return;
    }

    if (path !== '/api/products') {
        sendJson(response, 404, { error: 'Not found' });
        return;
    }

    if (request.method !== 'GET') {
        response.setHeader('Allow', 'GET');
        sendJson(response, 405, { error: 'Method not allowed' });
        return;
    }

    sendJson(response, 200, { products });
});

server.listen(port, host, () => {
    console.log(`GET http://${host}:${port}/api/products`);
    console.log(`POST http://${host}:${port}/payment/orders`);
});
