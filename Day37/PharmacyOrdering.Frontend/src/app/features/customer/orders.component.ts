import { Component, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Order } from '../../core/models/api.models';
import { OrderService } from '../../core/services/order.service';
import { ToastService } from '../../core/services/toast.service';
import { ConfirmDialogComponent } from '../../shared/components/confirm-dialog.component';
import { StatusLabelPipe } from '../../shared/pipes/status-label.pipe';

@Component({
  selector: 'app-orders',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink, StatusLabelPipe, ConfirmDialogComponent],
  template: `
    <div class="container">
      <div class="page-head">
        <div>
          <h1>My Orders</h1>
          <p>View order history, prescription verification progress, and delivery details.</p>
        </div>
        <a routerLink="/medicines" class="btn btn-outline btn-sm">Order More Medicines</a>
      </div>

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading your orders...</div>
      } @else if (orders().length === 0) {
        <div class="empty">
          <h3>No orders placed yet</h3>
          <a routerLink="/medicines" class="btn">Browse Medicines</a>
        </div>
      } @else {
        <div class="card table-wrap">
          <table>
            <thead>
              <tr>
                <th>Order #</th>
                <th>Date</th>
                <th>Items</th>
                <th>Total</th>
                <th>Order Status</th>
                <th>Payment</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (o of orders(); track o.orderId) {
                <tr>
                  <td><strong>{{ o.orderNumber }}</strong></td>
                  <td>{{ o.orderDate | date:'mediumDate' }}</td>
                  <td>
                    {{ o.items.length }} item(s)
                    @if (o.requiresPrescription) {
                      <span class="badge rx" style="margin-left: 4px;">Rx</span>
                    }
                  </td>
                  <td><strong>{{ o.totalAmount | currency:'USD':'symbol':'1.2-2' }}</strong></td>
                  <td>
                    <span class="badge" [class]="o.orderStatus.toLowerCase()">{{ o.orderStatus | statusLabel }}</span>
                  </td>
                  <td>
                    <span class="badge" [class]="o.paymentStatus.toLowerCase()">{{ o.paymentStatus | statusLabel }}</span>
                  </td>
                  <td class="right actions">
                    <a [routerLink]="['/orders', o.orderId]" class="btn btn-outline btn-sm">Details</a>
                    @if (canCancel(o)) {
                      <button type="button" class="btn btn-danger btn-sm" (click)="confirmCancel(o)">Cancel</button>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }

      <app-confirm-dialog
        [open]="!!pendingCancel()"
        title="Cancel Order"
        [message]="'Cancel order ' + (pendingCancel()?.orderNumber || '') + '?'"
        confirmText="Cancel Order"
        [danger]="true"
        (confirmed)="doCancel()"
        (cancelled)="pendingCancel.set(null)"
      />
    </div>
  `,
})
export class OrdersComponent implements OnInit {
  private orderService = inject(OrderService);
  private toast = inject(ToastService);

  orders = signal<Order[]>([]);
  loading = signal(true);
  pendingCancel = signal<Order | null>(null);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.orderService.getMyOrders().subscribe({
      next: (list) => {
        this.orders.set(list);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  canCancel(o: Order): boolean {
    return o.orderStatus === 'Pending' || o.orderStatus === 'PrescriptionReviewPending' || o.orderStatus === 'Approved';
  }

  confirmCancel(o: Order): void {
    this.pendingCancel.set(o);
  }

  doCancel(): void {
    const order = this.pendingCancel();
    if (!order) return;
    this.pendingCancel.set(null);
    this.orderService.cancelOrder(order.orderId).subscribe({
      next: () => {
        this.toast.success(`Order ${order.orderNumber} cancelled.`);
        this.load();
      },
      error: (err) => this.toast.error(err.error?.message || 'Unable to cancel order.'),
    });
  }
}
