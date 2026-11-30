import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Prescription, PrescriptionStatus } from '../../core/models/api.models';
import { AdminService } from '../../core/services/admin.service';
import { PrescriptionService } from '../../core/services/prescription.service';
import { ToastService } from '../../core/services/toast.service';
import { StatusLabelPipe } from '../../shared/pipes/status-label.pipe';

@Component({
  selector: 'app-prescription-review',
  standalone: true,
  imports: [DatePipe, FormsModule, StatusLabelPipe],
  template: `
    <div class="container">
      <div class="page-head">
        <div>
          <h1>Prescription Verification Queue</h1>
          <p>Inspect uploaded documents securely, review prescribed items, and record approval decisions.</p>
        </div>

        <div class="row">
          <select [(ngModel)]="statusFilter" (ngModelChange)="load()" style="width: 210px;">
            <option value="">All Statuses</option>
            <option value="Pending">Pending</option>
            <option value="UnderReview">Under Review</option>
            <option value="RequiresCorrection">Requires Correction</option>
            <option value="Approved">Approved</option>
            <option value="Rejected">Rejected</option>
          </select>
        </div>
      </div>

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading prescriptions...</div>
      } @else if (prescriptions().length === 0) {
        <div class="empty">No prescriptions match the selected filter.</div>
      } @else {
        <div class="rx-list">
          @for (rx of prescriptions(); track rx.prescriptionId) {
            <div class="card">
              <div class="row between">
                <div>
                  <div class="row" style="gap: 8px;">
                    <h3>{{ rx.referenceNumber }}</h3>
                    <span class="badge" [class]="rx.status.toLowerCase()">{{ rx.status | statusLabel }}</span>
                  </div>
                  <p class="muted" style="font-size: 13px;">
                    Customer: <strong>{{ rx.customerName }}</strong> · Uploaded {{ rx.uploadedAt | date:'medium' }} · File: {{ rx.originalFileName }}
                  </p>
                  @if (rx.patientNotes) {
                    <p class="hint">Customer Note: {{ rx.patientNotes }}</p>
                  }
                </div>
                <div class="row">
                  <button type="button" class="btn btn-outline btn-sm" (click)="openFile(rx)">View Document</button>
                  <button type="button" class="btn btn-soft btn-sm" (click)="startReview(rx)">Review</button>
                </div>
              </div>

              @if (rx.associatedOrders.length > 0) {
                <div class="assoc-box">
                  <strong>Associated Orders &amp; Prescribed Items:</strong>
                  @for (ord of rx.associatedOrders; track ord.orderId) {
                    <div class="assoc-order">
                      <span><strong>{{ ord.orderNumber }}</strong> ({{ ord.orderStatus | statusLabel }})</span>
                      <ul>
                        @for (item of ord.items; track item.medicineId) {
                          <li>
                            {{ item.medicineName }} — Qty: {{ item.quantity }}
                            @if (item.isPrescriptionRequired) {
                              <span class="badge rx">Rx Required</span>
                            }
                          </li>
                        }
                      </ul>
                    </div>
                  }
                </div>
              }

              @if (rx.reviewedByName) {
                <div class="hint" style="margin-top: 8px;">
                  Last reviewed by {{ rx.reviewedByName }} on {{ rx.reviewedAt | date:'medium' }}
                  @if (rx.pharmacistNotes) { · Notes: {{ rx.pharmacistNotes }} }
                  @if (rx.rejectionReason) { · Reason: {{ rx.rejectionReason }} }
                </div>
              }

              @if (activeRxId() === rx.prescriptionId) {
                <div class="review-panel">
                  <h4>Pharmacist Decision</h4>
                  <div class="form-grid">
                    <div class="field">
                      <label>Decision Status</label>
                      <select [(ngModel)]="decisionStatus">
                        <option value="UnderReview">Under Review</option>
                        <option value="Approved">Approve Prescription</option>
                        <option value="RequiresCorrection">Request Correction</option>
                        <option value="Rejected">Reject Prescription</option>
                      </select>
                    </div>
                    <div class="field">
                      <label>Pharmacist Review Notes</label>
                      <input type="text" [(ngModel)]="pharmacistNotes" placeholder="Verification observations" />
                    </div>
                    @if (decisionStatus === 'Rejected' || decisionStatus === 'RequiresCorrection') {
                      <div class="field full">
                        <label>Reason (Required for Rejection / Correction)</label>
                        <input type="text" [(ngModel)]="rejectionReason" placeholder="e.g. Blurry image, expired date, missing signature" />
                      </div>
                    }
                  </div>
                  <div class="row">
                    <button type="button" class="btn btn-sm" [disabled]="saving()" (click)="submitReview(rx.prescriptionId)">
                      {{ saving() ? 'Saving...' : 'Save Decision' }}
                    </button>
                    <button type="button" class="btn btn-outline btn-sm" (click)="activeRxId.set(null)">Cancel</button>
                  </div>
                </div>
              }
            </div>
          }
        </div>
      }
    </div>
  `,
  styles: [`
    .rx-list { display: flex; flex-direction: column; gap: 16px; }
    .assoc-box {
      margin-top: 12px;
      padding: 12px;
      background: var(--brand-tint);
      border-radius: 8px;
      font-size: 13px;
    }
    .assoc-order { margin-top: 6px; }
    .assoc-order ul { margin: 4px 0 0 18px; padding: 0; }
    .review-panel {
      margin-top: 14px;
      padding: 14px;
      border-top: 1px solid var(--line);
      background: #fafdfb;
      border-radius: 8px;
    }
  `],
})
export class PrescriptionReviewComponent implements OnInit {
  private adminService = inject(AdminService);
  private prescriptionService = inject(PrescriptionService);
  private toast = inject(ToastService);

  prescriptions = signal<Prescription[]>([]);
  loading = signal(true);
  saving = signal(false);
  statusFilter = '';

  activeRxId = signal<number | null>(null);
  decisionStatus: PrescriptionStatus = 'Approved';
  pharmacistNotes = '';
  rejectionReason = '';

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    const filter = this.statusFilter ? (this.statusFilter as PrescriptionStatus) : undefined;
    this.adminService.getPharmacistPrescriptions(filter).subscribe({
      next: (list) => {
        this.prescriptions.set(list);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  openFile(rx: Prescription): void {
    this.prescriptionService.downloadFile(rx.prescriptionId).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        window.open(url, '_blank', 'noopener');
      },
      error: () => this.toast.error('Unable to download prescription file.'),
    });
  }

  startReview(rx: Prescription): void {
    this.activeRxId.set(rx.prescriptionId);
    this.decisionStatus = rx.status === 'Pending' ? 'Approved' : rx.status;
    this.pharmacistNotes = rx.pharmacistNotes || '';
    this.rejectionReason = rx.rejectionReason || '';
  }

  submitReview(prescriptionId: number): void {
    this.saving.set(true);
    this.adminService
      .reviewPrescription(prescriptionId, {
        status: this.decisionStatus,
        pharmacistNotes: this.pharmacistNotes.trim() || undefined,
        rejectionReason: this.rejectionReason.trim() || undefined,
      })
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.activeRxId.set(null);
          this.toast.success('Prescription review saved.');
          this.load();
        },
        error: (err) => {
          this.saving.set(false);
          this.toast.error(err.error?.message || 'Failed to save prescription review.');
        },
      });
  }
}
