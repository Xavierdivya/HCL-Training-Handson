import { Component, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Order, Prescription } from '../../core/models/api.models';
import { OrderService } from '../../core/services/order.service';
import { PrescriptionService } from '../../core/services/prescription.service';
import { ToastService } from '../../core/services/toast.service';
import { StatusLabelPipe } from '../../shared/pipes/status-label.pipe';

@Component({
  selector: 'app-order-detail',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, FormsModule, RouterLink, StatusLabelPipe],
  template: `
    <div class="container">
      <a routerLink="/orders" style="display: inline-block; margin-bottom: 14px; font-weight: 600;">← Back to My Orders</a>

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading order details...</div>
      } @else if (!order()) {
        <div class="empty">Order not found.</div>
      } @else {
        @let o = order()!;
        <div class="card">
          <div class="row between">
            <div>
              <h1>Order {{ o.orderNumber }}</h1>
              <p class="muted">Placed on {{ o.orderDate | date:'medium' }}</p>
            </div>
            <div class="row">
              <span class="badge" [class]="o.orderStatus.toLowerCase()">{{ o.orderStatus | statusLabel }}</span>
              <span class="badge" [class]="o.paymentStatus.toLowerCase()">Payment: {{ o.paymentStatus | statusLabel }}</span>
            </div>
          </div>

          @if (o.orderStatus === 'PrescriptionReviewPending') {
            <div class="alert alert-warn" style="margin-top: 14px;">
              This order is awaiting pharmacist prescription verification ({{ o.prescriptionReference }} — {{ o.prescriptionStatus | statusLabel }}). Fulfillment begins once approved.
            </div>
          }

          @if (o.orderStatus === 'PrescriptionReviewPending' && o.prescriptionStatus === 'RequiresCorrection') {
            <div class="card" style="background: var(--brand-tint); margin-top: 12px;">
              <h3>Attach Corrected Prescription</h3>
              <div class="row">
                <select [(ngModel)]="replacementRxId" style="max-width: 340px;">
                  <option [ngValue]="null">Select updated prescription</option>
                  @for (rx of prescriptions(); track rx.prescriptionId) {
                    @if (rx.status !== 'Rejected') {
                      <option [ngValue]="rx.prescriptionId">{{ rx.referenceNumber }} ({{ rx.status }})</option>
                    }
                  }
                </select>
                <button type="button" class="btn btn-sm" [disabled]="!replacementRxId" (click)="attachRx(o.orderId)">
                  Attach Prescription
                </button>
              </div>
            </div>
          }

          <div class="info-grid" style="margin-top: 18px;">
            <div>
              <h3>Delivery Details</h3>
              <p><strong>{{ o.deliveryRecipient }}</strong></p>
              <p class="muted">{{ o.deliveryPhone }}</p>
              <p class="muted">{{ o.deliveryAddressSnapshot }}</p>
              @if (o.notes) {
                <p class="hint">Notes: {{ o.notes }}</p>
              }
            </div>

            <div>
              <h3>Payment &amp; Prescription</h3>
              @if (o.payment) {
                <p>Method: <strong>{{ o.payment.paymentMethod | statusLabel }}</strong></p>
                <p class="muted">Provider: {{ o.payment.providerName }}</p>
                <p class="muted">Ref: {{ o.payment.transactionReference }}</p>
              }
              @if (o.prescriptionReference) {
                <p>Prescription: <strong>{{ o.prescriptionReference }}</strong> ({{ o.prescriptionStatus | statusLabel }})</p>
              }
            </div>
          </div>

          <h3 style="margin-top: 22px;">Order Items</h3>
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Medicine</th>
                  <th>Type</th>
                  <th>Unit Price</th>
                  <th>Qty</th>
                  <th class="right">Subtotal</th>
                </tr>
              </thead>
              <tbody>
                @for (item of o.items; track item.orderItemId) {
                  <tr>
                    <td>
                      <strong>{{ item.medicineName }}</strong>
                      <div class="muted" style="font-size: 12px;">{{ item.brandName }}</div>
                    </td>
                    <td>
                      <span class="badge" [class]="item.isPrescriptionRequired ? 'rx' : 'otc'">
                        {{ item.isPrescriptionRequired ? 'Rx' : 'OTC' }}
                      </span>
                    </td>
                    <td>{{ item.unitPrice | currency:'USD':'symbol':'1.2-2' }}</td>
                    <td>{{ item.quantity }}</td>
                    <td class="right"><strong>{{ item.subTotal | currency:'USD':'symbol':'1.2-2' }}</strong></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <div class="row between" style="margin-top: 16px; padding-top: 14px; border-top: 1px solid var(--line);">
            <span style="font-size: 18px; font-weight: 700;">Total Amount</span>
            <span style="font-size: 22px; font-weight: 700; color: var(--brand-dark);">
              {{ o.totalAmount | currency:'USD':'symbol':'1.2-2' }}
            </span>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .info-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: 20px; }
  `],
})
export class OrderDetailComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private orderService = inject(OrderService);
  private prescriptionService = inject(PrescriptionService);
  private toast = inject(ToastService);

  order = signal<Order | null>(null);
  prescriptions = signal<Prescription[]>([]);
  loading = signal(true);
  replacementRxId: number | null = null;

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!id) {
      this.loading.set(false);
      return;
    }

    this.orderService.getMyOrderById(id).subscribe({
      next: (o) => {
        this.order.set(o);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });

    this.prescriptionService.getMyPrescriptions().subscribe({
      next: (list) => this.prescriptions.set(list),
    });
  }

  attachRx(orderId: number): void {
    if (!this.replacementRxId) return;
    this.orderService.attachPrescription(orderId, this.replacementRxId).subscribe({
      next: (updated) => {
        this.order.set(updated);
        this.toast.success('Updated prescription attached to order.');
      },
      error: (err) => this.toast.error(err.error?.message || 'Unable to attach prescription.'),
    });
  }
}
