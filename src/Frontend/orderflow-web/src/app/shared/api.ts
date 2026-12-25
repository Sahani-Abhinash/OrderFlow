import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, exhaustMap, map, Observable, of, scan, timer } from 'rxjs';

export type OrderStatus = 'Pending' | 'Confirmed' | 'Rejected';

export interface Order {
  id: string;
  productId: string;
  quantity: number;
  status: OrderStatus;
  createdAt: string;
}

export interface StockItem {
  productId: string;
  available: number;
}

@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);

  placeOrder(productId: string, quantity: number): Observable<Order> {
    return this.http.post<Order>('/api/orders', { productId, quantity });
  }

  getOrders(): Observable<Order[]> {
    return this.http.get<Order[]>('/api/orders');
  }

  getOrder(id: string): Observable<Order> {
    return this.http.get<Order>(`/api/orders/${encodeURIComponent(id)}`);
  }

  getStock(): Observable<StockItem[]> {
    return this.http.get<StockItem[]>('/api/stock');
  }

  setStock(productId: string, available: number): Observable<StockItem> {
    return this.http.put<StockItem>(`/api/stock/${productId}`, { available });
  }
}

export interface Live<T> {
  data?: T;
  /** The latest request failed. `data` still holds the last good answer, if there was one. */
  failed: boolean;
  /** HTTP status of the failure, or 0 if there was no answer at all. */
  errorStatus?: number;
}

/** Asks again and again, and survives failures. A slow answer is never overtaken by a new request. */
export function poll<T>(milliseconds: number, request: () => Observable<T>): Observable<Live<T>> {
  return timer(0, milliseconds).pipe(
    exhaustMap(() =>
      request().pipe(
        map((data): Live<T> => ({ data, failed: false })),
        catchError((error) => of<Live<T>>({ failed: true, errorStatus: error.status })),
      ),
    ),
    scan((previous, next) => (next.failed ? { ...next, data: previous.data } : next)),
  );
}
