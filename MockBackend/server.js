const http = require('node:http');

const host = '127.0.0.1';
const port = 8080;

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

const server = http.createServer((request, response) => {
    const [path] = request.url.split('?');
    response.setHeader('Content-Type', 'application/json; charset=utf-8');

    if (path !== '/api/products') {
        response.statusCode = 404;
        response.end(JSON.stringify({ error: 'Not found' }));
        return;
    }

    if (request.method !== 'GET') {
        response.statusCode = 405;
        response.setHeader('Allow', 'GET');
        response.end(JSON.stringify({ error: 'Method not allowed' }));
        return;
    }

    response.end(JSON.stringify({ products }));
});

server.listen(port, host, () => {
    console.log(`GET http://${host}:${port}/api/products`);
});
