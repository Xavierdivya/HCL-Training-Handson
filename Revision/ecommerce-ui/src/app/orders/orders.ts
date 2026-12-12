import { CommonModule } from '@angular/common';
import { Component, DestroyRef, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { OrderData, OrdersService } from '../services/orders';
import { TokenService } from '../services/token';

@Component({ selector: 'app-orders', standalone: true, imports: [CommonModule, RouterLink], templateUrl: './orders.html', styleUrl: './orders.css' })
export class Orders {
  private service = inject(OrdersService); private token = inject(TokenService); private destroyRef = inject(DestroyRef);
  readonly isAdmin = this.token.getRole() === 'Admin';
  orders: OrderData[] = []; loading = true; error = ''; workingOrderId: number | null = null;
  constructor() { this.load(); }
  load(): void {
    this.loading = true; this.error = '';
    this.service.history().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: orders => { this.orders = orders; this.loading = false; },
      error: response => { this.error = response?.error?.message ?? 'Unable to load orders.'; this.loading = false; }
    });
  }
  cancel(id: number): void {
    this.workingOrderId = id; this.error = '';
    this.service.cancel(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.workingOrderId = null; this.load(); },
      error: response => { this.workingOrderId = null; this.error = response?.error?.message ?? 'Unable to cancel this order.'; }
    });
  }
  updateStatus(order: OrderData, value: string): void {
    if (!value) return;
    this.workingOrderId = order.orderId; this.error = '';
    this.service.updateStatus(order.orderId, value).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.workingOrderId = null; this.load(); },
      error: response => { this.workingOrderId = null; this.error = response?.error?.message ?? 'Unable to update order status.'; }
    });
  }
}
