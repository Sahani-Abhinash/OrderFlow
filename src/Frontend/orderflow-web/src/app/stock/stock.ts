import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { merge, of, Subject, switchMap } from 'rxjs';

import { Api, poll } from '../shared/api';
import { Product, PRODUCTS } from '../shared/products';

@Component({
  selector: 'app-stock',
  templateUrl: './stock.html',
  styleUrl: './stock.css',
})
export class StockPage {
  private readonly api = inject(Api);
  private readonly saved = new Subject<void>();

  // Starts again after each save, so the new number shows straight away
  protected readonly stock = toSignal(
    merge(of(undefined), this.saved).pipe(switchMap(() => poll(3000, () => this.api.getStock()))),
  );
  protected readonly saving = signal<string | null>(null);
  protected readonly message = signal<{ productId: string; text: string; error: boolean } | null>(null);

  protected readonly rows = computed(() =>
    PRODUCTS.map((product) => ({
      product,
      available: this.stock()?.data?.find((item) => item.productId === product.id)?.available,
    })),
  );

  protected save(product: Product, field: HTMLInputElement): void {
    const available = field.valueAsNumber;
    if (!Number.isInteger(available) || available < 0) {
      this.message.set({ productId: product.id, text: 'Enter 0 or more.', error: true });
      return;
    }

    this.message.set(null);
    this.saving.set(product.id);
    this.api.setStock(product.id, available).subscribe({
      next: () => {
        this.saving.set(null);
        this.message.set({ productId: product.id, text: 'Saved', error: false });
        field.value = '';
        this.saved.next();
      },
      error: () => {
        this.saving.set(null);
        this.message.set({ productId: product.id, text: 'Not saved. Try again.', error: true });
      },
    });
  }
}
