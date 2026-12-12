import { CommonModule } from '@angular/common'; import { Component, DestroyRef, inject } from '@angular/core'; import { RouterLink } from '@angular/router'; import { takeUntilDestroyed } from '@angular/core/rxjs-interop'; import { CartService } from '../services/cart';
@Component({ selector: 'app-shopping-cart', standalone: true, imports: [CommonModule, RouterLink], templateUrl: './cart.html', styleUrl: './cart.css' })
export class ShoppingCart {
  private cartService = inject(CartService); private destroyRef = inject(DestroyRef); readonly cart$ = this.cartService.cart$; error = '';
  constructor() { this.cartService.refresh().pipe(takeUntilDestroyed(this.destroyRef)).subscribe(); }
  update(productId: number, value: string): void { const quantity = Number(value); if (!Number.isInteger(quantity) || quantity < 1) return; this.cartService.update(productId, quantity).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ error: e => this.error = e?.error?.message ?? 'Could not update the cart.' }); }
  remove(productId: number): void { this.cartService.remove(productId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ error: e => this.error = e?.error?.message ?? 'Could not remove the item.' }); }
}
