import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';

import { Api, poll } from '../shared/api';
import { ProductPicture } from '../shared/product-picture';
import { Product, PRODUCTS } from '../shared/products';

@Component({
  selector: 'app-shop',
  imports: [ProductPicture],
  templateUrl: './shop.html',
  styleUrl: './shop.css',
})
export class Shop {
  private readonly api = inject(Api);
  private readonly router = inject(Router);

  protected readonly stock = toSignal(poll(5000, () => this.api.getStock()));
  protected readonly ordering = signal<string | null>(null);
  protected readonly error = signal<{ productId: string; text: string } | null>(null);

  protected readonly items = computed(() => {
    const stock = this.stock();
    return PRODUCTS.map((product) => {
      const available = stock?.data?.find((item) => item.productId === product.id)?.available ?? 0;
      // If the stock is unknown, the order is still allowed: Inventory Service decides later
      const known = stock?.data !== undefined && !stock.failed;
      return { product, known, available, soldOut: known && available === 0 };
    });
  });

  protected order(product: Product, quantity: number): void {
    if (!Number.isInteger(quantity) || quantity < 1) {
      this.error.set({ productId: product.id, text: 'Enter a quantity of 1 or more.' });
      return;
    }

    this.error.set(null);
    this.ordering.set(product.id);
    this.api.placeOrder(product.id, quantity).subscribe({
      next: (order) => this.router.navigate(['/orders', order.id]),
      error: () => {
        this.ordering.set(null);
        this.error.set({ productId: product.id, text: 'We could not confirm your order. Check Orders before you try again.' });
      },
    });
  }
}
