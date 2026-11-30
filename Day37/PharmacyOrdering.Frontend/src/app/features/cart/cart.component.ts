import { Component, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { CartItem } from '../../core/models/api.models';
import { CartService } from '../../core/services/cart.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-cart',
  standalone: true,
  imports: [CurrencyPipe, RouterLink],
  template: `
    <div class="container">
      <div class="page-head">
        <div>
          <h1>Shopping Cart</h1>
          <p>Review quantities, stock availability, and prescription requirements before checkout.</p>
        </div>
        <a routerLink="/medicines" class="btn btn-outline btn-sm">Continue Shopping</a>
      </div>

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading your cart...</div>
      } @else if (!cartService.cart() || cartService.cart()!.items.length === 0) {
        <div class="empty">
          <h3>Your cart is empty</h3>
          <p>Browse our medicine catalogue to add over-the-counter or prescription items.</p>
          <a routerLink="/medicines" class="btn" style="margin-top: 10px;">Browse Medicines</a>
        </div>
      } @else {
        @let cart = cartService.cart()!;

        @if (cart.requiresPrescription) {
          <div class="alert alert-info">
            One or more items in your cart require a valid prescription. You can attach or upload a prescription during checkout, and an authorized pharmacist will verify it before fulfillment.
          </div>
        }

        <div class="cart-grid">
          <div class="card table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Medicine</th>
                  <th>Unit Price</th>
                  <th>Quantity</th>
                  <th>Line Total</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                @for (item of cart.items; track item.cartItemId) {
                  <tr>
                    <td>
                      <div class="row" style="gap: 8px;">
                        <strong>{{ item.medicineName }}</strong>
                        @if (item.isPrescriptionRequired) {
                          <span class="badge rx">Rx</span>
                        } @else {
                          <span class="badge otc">OTC</span>
                        }
                      </div>
                      <div class="muted" style="font-size: 12px;">
                        {{ item.genericName }} · {{ item.brandName }} · Available: {{ item.availableStock }}
                      </div>
                    </td>
                    <td>{{ item.unitPrice | currency:'USD':'symbol':'1.2-2' }}</td>
                    <td>
                      <div class="qty-box">
                        <button type="button" class="btn btn-outline btn-sm" (click)="changeQty(item, -1)">−</button>
                        <span>{{ item.quantity }}</span>
                        <button
                          type="button"
                          class="btn btn-outline btn-sm"
                          [disabled]="item.quantity >= item.availableStock"
                          (click)="changeQty(item, 1)"
                        >+</button>
                      </div>
                    </td>
                    <td><strong>{{ item.lineTotal | currency:'USD':'symbol':'1.2-2' }}</strong></td>
                    <td class="right">
                      <button type="button" class="btn btn-danger btn-sm" (click)="remove(item)">Remove</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <aside class="card summary-card">
            <h3>Order Summary</h3>
            <div class="sum-row">
              <span>Items ({{ cart.totalItems }})</span>
              <span>{{ cart.subtotal | currency:'USD':'symbol':'1.2-2' }}</span>
            </div>
            <div class="sum-row total">
              <span>Estimated Total</span>
              <span>{{ cart.total | currency:'USD':'symbol':'1.2-2' }}</span>
            </div>
            <p class="hint">Final prices and stock are validated on the server at checkout.</p>
            <a routerLink="/checkout" class="btn btn-block" style="margin-top: 12px;">Proceed to Checkout</a>
          </aside>
        </div>
      }
    </div>
  `,
  styles: [`
    .cart-grid {
      display: grid;
      grid-template-columns: 1fr 310px;
      gap: 20px;
      align-items: start;
    }
    .qty-box { display: inline-flex; align-items: center; gap: 8px; }
    .qty-box span { min-width: 24px; text-align: center; font-weight: 600; }
    .sum-row {
      display: flex;
      justify-content: space-between;
      padding: 10px 0;
      border-bottom: 1px solid var(--line);
    }
    .sum-row.total { font-weight: 700; font-size: 18px; color: var(--brand-dark); border-bottom: none; }
    @media (max-width: 860px) {
      .cart-grid { grid-template-columns: 1fr; }
    }
  `],
})
export class CartComponent implements OnInit {
  cartService = inject(CartService);
  private toast = inject(ToastService);
  loading = signal(true);

  ngOnInit(): void {
    this.cartService.loadCart().subscribe({
      next: () => this.loading.set(false),
      error: () => this.loading.set(false),
    });
  }

  changeQty(item: CartItem, delta: number): void {
    const nextQty = item.quantity + delta;
    if (nextQty <= 0) {
      this.remove(item);
      return;
    }
    this.cartService.updateQuantity(item.cartItemId, nextQty).subscribe({
      error: (err) => this.toast.error(err.error?.message || 'Could not update quantity.'),
    });
  }

  remove(item: CartItem): void {
    this.cartService.removeItem(item.cartItemId).subscribe({
      next: () => this.toast.info(`Removed ${item.medicineName} from cart.`),
      error: (err) => this.toast.error(err.error?.message || 'Could not remove item.'),
    });
  }
}
