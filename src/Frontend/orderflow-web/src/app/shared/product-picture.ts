import { Component, input } from '@angular/core';

@Component({
  selector: 'app-product-picture',
  template: `
    <svg viewBox="0 0 200 130" aria-hidden="true">
      @switch (name()) {
        @case ('Keyboard') {
          <rect class="body" x="20" y="38" width="160" height="58" rx="8" />
          @for (row of [48, 60, 72]; track row) {
            @for (key of keys; track key) {
              <rect class="part" [attr.x]="30 + key * 14.2" [attr.y]="row" width="11" height="9" rx="2" />
            }
          }
          <rect class="accent" x="66" y="84" width="68" height="6" rx="2" />
        }
        @case ('Mouse') {
          <rect class="body" x="70" y="18" width="60" height="94" rx="30" />
          <path class="line" d="M100 18v38M70 56h60" />
          <rect class="accent" x="95" y="30" width="10" height="18" rx="5" />
        }
        @case ('Monitor') {
          <path class="part" d="M90 88h20v18H90z" />
          <rect class="part" x="68" y="104" width="64" height="8" rx="4" />
          <rect class="body" x="28" y="14" width="144" height="80" rx="6" />
          <rect class="accent" x="36" y="22" width="128" height="64" rx="2" />
        }
        @case ('Headset') {
          <path class="band" d="M58 78V66a42 42 0 0 1 84 0v12" />
          <rect class="body" x="46" y="68" width="24" height="40" rx="10" />
          <rect class="body" x="130" y="68" width="24" height="40" rx="10" />
          <path class="line" d="M142 108c0 10-12 12-26 12" />
          <rect class="accent" x="100" y="115" width="18" height="9" rx="4.5" />
        }
      }
    </svg>
  `,
  styles: `
    svg { display: block; width: 100%; height: auto; }
    .body { fill: #24324a; }
    .part { fill: #6b7c99; }
    .accent { fill: #f2a541; }
    .line { fill: none; stroke: #6b7c99; stroke-width: 3; stroke-linecap: round; }
    .band { fill: none; stroke: #24324a; stroke-width: 10; stroke-linecap: round; }
  `,
})
export class ProductPicture {
  readonly name = input.required<string>();
  protected readonly keys = Array.from({ length: 10 }, (_, index) => index);
}
