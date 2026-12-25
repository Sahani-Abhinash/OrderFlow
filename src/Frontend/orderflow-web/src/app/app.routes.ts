import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', title: 'Shop | OrderFlow', loadComponent: () => import('./shop/shop').then((m) => m.Shop) },
  { path: 'orders', title: 'Orders | OrderFlow', loadComponent: () => import('./orders/orders').then((m) => m.Orders) },
  {
    path: 'orders/:id',
    title: 'Order | OrderFlow',
    loadComponent: () => import('./order-details/order-details').then((m) => m.OrderDetails),
  },
  { path: 'stock', title: 'Stock | OrderFlow', loadComponent: () => import('./stock/stock').then((m) => m.StockPage) },
  { path: '**', redirectTo: '' },
];
