import { DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';

import { Api, poll } from '../shared/api';
import { productName } from '../shared/products';

@Component({
  selector: 'app-orders',
  imports: [DatePipe, RouterLink],
  templateUrl: './orders.html',
})
export class Orders {
  private readonly api = inject(Api);
  protected readonly orders = toSignal(poll(3000, () => this.api.getOrders()));
  protected readonly productName = productName;
}
