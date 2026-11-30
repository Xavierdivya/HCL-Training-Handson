import { Component, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Order, OrderStatus } from '../../core/models/api.models';
import { AdminService } from '../../core/services/admin.service';
import { ToastService } from '../../core/services/toast.service';
import { StatusLabelPipe } from '../../shared/pipes/status-label.pipe';

@Component({
  selector: 'app-admin-orders',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, FormsModule, StatusLabelPipe],
  template: `
    <div class="container">
      <div class="page-head">
        <div>
          <h1>Order Management</h1>
          <p>Review customer orders, payment status, prescription status, and fulfillment progress.</p>
        </div>

        <select [(ngModel)]="statusFilter" (ngModelChange)="load()" style="width: 220px;">
          <option value="">All Order Statuses</option>
          <option value="Pending">Pending</option>
          <option value="PrescriptionReviewPending">Prescription Review Pending</option>
          <option value="Approved">Approved</option>
          <option value="Processing">Processing</option>
          <option value="Shipped">Shipped</option>
          <option value="Delivered">Delivered</option>
          <option value="Cancelled">Cancelled</option>
          <option value="Rejected">Rejected</option>
        </select>
      </div>

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading orders...</div>
      } @else if (orders().length === 0) {
        <div class="empty">No orders found.</div>
      } @else {
        <div class="card table-wrap">
          <table>
            <thead>
              <tr>
                <th>Order #</th>
                <th>Customer</th>
                <th>Items</th>
                <th>Rx</th>
                <th>Total</th>
                <th>Payment</th>
                <th>Status</th>
                <th>Update Status</th>
              </tr>
            </thead>
            <tbody>
              @for (o of orders(); track o.orderId) {
                <tr>
                  <td>
                    <strong>{{ o.orderNumber }}</strong>
                    <div class="hint">{{ o.orderDate | date:'short' }}</div>
                  </td>
                  <td>
                    {{ o.customerName }}
                    <div class="hint">{{ o.customerEmail }}</div>
                  </td>
                  <td>
                    @for (i of o.items; track i.orderItemId) {
                      <div style="font-size: 13px;">{{ i.quantity }} × {{ i.medicineName }}</div>
                    }
                  </td>
                  <td>
                    @if (o.requiresPrescription) {
                      <span class="badge" [class]="(o.prescriptionStatus || 'pending').toLowerCase()">
                        {{ o.prescriptionReference }} ({{ o.prescriptionStatus | statusLabel }})
                      </span>
                    } @else {
                      <span class="badge otc">OTC</span>
                    }
                  </td>
                  <td><strong>{{ o.totalAmount | currency:'USD':'symbol':'1.2-2' }}</strong></td>
                  <td>
                    <span class="badge" [class]="o.paymentStatus.toLowerCase()">{{ o.paymentStatus | statusLabel }}</span>
                    @if (o.payment) {
                      <div class="hint">{{ o.payment.paymentMethod | statusLabel }}</div>
                    }
                  </td>
                  <td><span class="badge" [class]="o.orderStatus.toLowerCase()">{{ o.orderStatus | statusLabel }}</span></td>
                  <td>
                    <div class="row" style="gap: 6px; flex-wrap: nowrap;">
                      <select
                        [ngModel]="selectedStatus[o.orderId] ?? o.orderStatus"
                        (ngModelChange)="selectedStatus[o.orderId] = $event"
                        style="width: 150px;"
                      >
                        <option value="Approved">Approved</option>
                        <option value="Processing">Processing</option>
                        <option value="Shipped">Shipped</option>
                        <option value="Delivered">Delivered</option>
                        <option value="Cancelled">Cancelled</option>
                        <option value="Rejected">Rejected</option>
                      </select>
                      <button type="button" class="btn btn-outline btn-sm" (click)="updateStatus(o)">Apply</button>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </div>
  `,
})
export class AdminOrdersComponent implements OnInit {
  private adminService = inject(AdminService);
  private toast = inject(ToastService);

  orders = signal<Order[]>([]);
  loading = signal(true);
  statusFilter = '';
  selectedStatus: Record<number, OrderStatus> = {};

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    const filter = this.statusFilter ? (this.statusFilter as OrderStatus) : undefined;
    this.adminService.getAllOrders(filter).subscribe({
      next: (list) => {
        this.orders.set(list);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  updateStatus(o: Order): void {
    const nextStatus = this.selectedStatus[o.orderId] ?? o.orderStatus;
    this.adminService.updateOrderStatus(o.orderId, nextStatus).subscribe({
      next: () => {
        this.toast.success(`Order ${o.orderNumber} updated to ${nextStatus}.`);
        this.load();
      },
      error: (err) => this.toast.error(err.error?.message || 'Unable to update order status.'),
    });
  }
}
