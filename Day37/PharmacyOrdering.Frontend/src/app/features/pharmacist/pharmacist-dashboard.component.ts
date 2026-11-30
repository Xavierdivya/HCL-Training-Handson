import { Component, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Order, PharmacistDashboardStats } from '../../core/models/api.models';
import { AdminService } from '../../core/services/admin.service';
import { ToastService } from '../../core/services/toast.service';
import { StatusLabelPipe } from '../../shared/pipes/status-label.pipe';

@Component({
  selector: 'app-pharmacist-dashboard',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink, StatusLabelPipe],
  template: `
    <div class="container">
      <div class="page-head">
        <div>
          <h1>Pharmacist Dashboard</h1>
          <p>Review pending prescriptions and oversee prescription-required orders.</p>
        </div>
        <a routerLink="/pharmacist/prescriptions" class="btn btn-sm">Review Prescriptions</a>
      </div>

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading pharmacist metrics...</div>
      } @else {
        @if (stats(); as s) {
          <div class="stat-grid">
            <div class="stat-card">
              <div class="label">Total Prescriptions</div>
              <div class="value">{{ s.totalPrescriptions }}</div>
            </div>
            <div class="stat-card">
              <div class="label">Pending Review</div>
              <div class="value">{{ s.pendingPrescriptions }}</div>
            </div>
            <div class="stat-card">
              <div class="label">Under Review</div>
              <div class="value">{{ s.underReviewPrescriptions }}</div>
            </div>
            <div class="stat-card">
              <div class="label">Approved</div>
              <div class="value">{{ s.approvedPrescriptions }}</div>
            </div>
            <div class="stat-card">
              <div class="label">Rejected</div>
              <div class="value">{{ s.rejectedPrescriptions }}</div>
            </div>
            <div class="stat-card">
              <div class="label">Orders Awaiting Review</div>
              <div class="value">{{ s.ordersAwaitingReview }}</div>
            </div>
          </div>
        }

        <div class="card">
          <div class="row between" style="margin-bottom: 12px;">
            <h2>Orders Awaiting Prescription Verification</h2>
            <a routerLink="/pharmacist/prescriptions" class="btn btn-outline btn-sm">Open Prescription Queue</a>
          </div>

          @if (awaitingOrders().length === 0) {
            <div class="empty">No orders are currently awaiting pharmacist verification.</div>
          } @else {
            <div class="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Order #</th>
                    <th>Customer</th>
                    <th>Prescription Ref</th>
                    <th>Rx Items</th>
                    <th>Total</th>
                    <th>Placed</th>
                    <th>Status</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  @for (o of awaitingOrders(); track o.orderId) {
                    <tr>
                      <td><strong>{{ o.orderNumber }}</strong></td>
                      <td>
                        {{ o.customerName }}
                        <div class="hint">{{ o.customerEmail }}</div>
                      </td>
                      <td>
                        <strong>{{ o.prescriptionReference || '—' }}</strong>
                        @if (o.prescriptionStatus) {
                          <div class="hint">{{ o.prescriptionStatus | statusLabel }}</div>
                        }
                      </td>
                      <td>
                        @for (item of o.items; track item.orderItemId) {
                          <div style="font-size: 13px;">
                            {{ item.quantity }} × {{ item.medicineName }}
                            @if (item.isPrescriptionRequired) {
                              <span class="badge rx">Rx</span>
                            }
                          </div>
                        }
                      </td>
                      <td><strong>{{ o.totalAmount | currency:'USD':'symbol':'1.2-2' }}</strong></td>
                      <td>{{ o.orderDate | date:'short' }}</td>
                      <td><span class="badge pending">{{ o.orderStatus | statusLabel }}</span></td>
                      <td class="right actions">
                        <button
                          type="button"
                          class="btn btn-sm"
                          [disabled]="o.prescriptionStatus !== 'Approved'"
                          (click)="approveOrder(o)"
                        >Approve Order</button>
                        <button type="button" class="btn btn-danger btn-sm" (click)="rejectOrder(o)">Reject</button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </div>
      }
    </div>
  `,
})
export class PharmacistDashboardComponent implements OnInit {
  private adminService = inject(AdminService);
  private toast = inject(ToastService);

  stats = signal<PharmacistDashboardStats | null>(null);
  awaitingOrders = signal<Order[]>([]);
  loading = signal(true);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.adminService.getPharmacistDashboard().subscribe({
      next: (s) => this.stats.set(s),
    });
    this.adminService.getOrdersAwaitingReview().subscribe({
      next: (orders) => {
        this.awaitingOrders.set(orders);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  approveOrder(order: Order): void {
    this.adminService.pharmacistUpdateOrderStatus(order.orderId, 'Approved').subscribe({
      next: () => {
        this.toast.success(`Order ${order.orderNumber} approved for fulfillment.`);
        this.load();
      },
      error: (err) => this.toast.error(err.error?.message || 'Unable to approve order.'),
    });
  }

  rejectOrder(order: Order): void {
    this.adminService.pharmacistUpdateOrderStatus(order.orderId, 'Rejected').subscribe({
      next: () => {
        this.toast.info(`Order ${order.orderNumber} rejected.`);
        this.load();
      },
      error: (err) => this.toast.error(err.error?.message || 'Unable to reject order.'),
    });
  }
}
