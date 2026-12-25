import { DatePipe } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { switchMap, takeWhile } from 'rxjs';

import { Api, poll } from '../shared/api';
import { productName } from '../shared/products';

const SLOW_AFTER_MS = 15_000;

@Component({
  selector: 'app-order-details',
  imports: [DatePipe, RouterLink],
  templateUrl: './order-details.html',
  styleUrl: './order-details.css',
})
export class OrderDetails {
  private readonly api = inject(Api);

  /** Filled from the address: /orders/:id */
  readonly id = input.required<string>();

  // Confirmed and Rejected are final, and a missing order stays missing, so there is no need to keep asking
  protected readonly order = toSignal(
    toObservable(this.id).pipe(
      switchMap((id) =>
        poll(1000, () => this.api.getOrder(id)).pipe(
          takeWhile((result) => result.errorStatus !== 404 && (result.failed || result.data?.status === 'Pending'), true),
        ),
      ),
    ),
  );

  protected readonly slow = computed(() => {
    const order = this.order()?.data;
    return order?.status === 'Pending' && Date.now() - Date.parse(order.createdAt) > SLOW_AFTER_MS;
  });

  protected readonly productName = productName;
}
