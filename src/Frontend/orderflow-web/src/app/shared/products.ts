export interface Product {
  id: string;
  name: string;
  description: string;
}

// Temporary: Product Service will provide this list (task 6.1)
export const PRODUCTS: readonly Product[] = [
  { id: '11111111-1111-1111-1111-111111111111', name: 'Keyboard', description: 'Compact layout with quiet keys' },
  { id: '22222222-2222-2222-2222-222222222222', name: 'Mouse', description: 'Wireless, with two side buttons' },
  { id: '33333333-3333-3333-3333-333333333333', name: 'Monitor', description: '27 inch screen on a height-adjustable stand' },
  { id: '44444444-4444-4444-4444-444444444444', name: 'Headset', description: 'Over-ear, with a fold-away microphone' },
];

export function productName(id: string): string {
  return PRODUCTS.find((product) => product.id === id)?.name ?? 'Unknown product';
}
