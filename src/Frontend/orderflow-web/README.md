# OrderFlow website

The Angular website for OrderFlow: shop, orders and stock.

```powershell
npm install
npm start      # http://localhost:4200
npm run build
```

It needs Order Service (port 5101) and Inventory Service (port 5102). During development,
`proxy.conf.json` forwards `/api/orders` and `/api/stock` to them, so the browser only talks to one address.

The product list is fixed in `src/app/shared/products.ts` until Product Service exists.
