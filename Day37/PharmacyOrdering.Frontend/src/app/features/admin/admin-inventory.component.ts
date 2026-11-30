import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import {
  InventoryAlerts,
  InventoryTransaction,
  Medicine,
  MedicineBatch,
} from '../../core/models/api.models';
import { AdminService } from '../../core/services/admin.service';
import { MedicineService } from '../../core/services/medicine.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-admin-inventory',
  standalone: true,
  imports: [DatePipe, FormsModule, ReactiveFormsModule],
  template: `
    <div class="container">
      <div class="page-head">
        <div>
          <h1>Inventory &amp; Batch Management</h1>
          <p>Add stock batches, monitor expiry dates, adjust quantities, and inspect audit transactions.</p>
        </div>
      </div>

      <div class="card">
        <h3>Add Inventory Batch</h3>
        <form [formGroup]="batchForm" (ngSubmit)="addBatch()" class="form-grid" style="margin-top: 12px;">
          <div class="field">
            <label>Medicine</label>
            <select formControlName="medicineId">
              <option [ngValue]="0" disabled>Select medicine</option>
              @for (m of medicines(); track m.medicineId) {
                <option [ngValue]="m.medicineId">{{ m.name }} ({{ m.sku }})</option>
              }
            </select>
          </div>
          <div class="field">
            <label>Batch Number</label>
            <input type="text" formControlName="batchNumber" placeholder="B2026-099" />
          </div>
          <div class="field">
            <label>Expiry Date</label>
            <input type="date" formControlName="expiryDate" />
          </div>
          <div class="field">
            <label>Quantity</label>
            <input type="number" min="1" formControlName="quantity" />
          </div>
          <div class="field full">
            <button type="submit" class="btn btn-sm" [disabled]="batchForm.invalid || saving()">
              {{ saving() ? 'Adding...' : 'Add Batch' }}
            </button>
          </div>
        </form>
      </div>

      <div class="spacer"></div>

      @if (alerts(); as a) {
        @if (a.lowStockMedicines.length > 0 || a.expiredBatches.length > 0 || a.nearExpiryBatches.length > 0) {
          <div class="alert alert-warn">
            Alerts: {{ a.lowStockMedicines.length }} low-stock medicine(s), {{ a.expiredBatches.length }} expired batch(es), {{ a.nearExpiryBatches.length }} near-expiry batch(es).
          </div>
        }
      }

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading batches...</div>
      } @else {
        <div class="card table-wrap">
          <h3>Inventory Batches</h3>
          <table>
            <thead>
              <tr>
                <th>Medicine</th>
                <th>Batch #</th>
                <th>Expiry Date</th>
                <th>Initial</th>
                <th>Available</th>
                <th>Status</th>
                <th>Adjust Qty</th>
              </tr>
            </thead>
            <tbody>
              @for (b of batches(); track b.batchId) {
                <tr>
                  <td><strong>{{ b.medicineName }}</strong><div class="hint">{{ b.sku }}</div></td>
                  <td>{{ b.batchNumber }}</td>
                  <td>{{ b.expiryDate }}</td>
                  <td>{{ b.initialQuantity }}</td>
                  <td><strong>{{ b.availableQuantity }}</strong></td>
                  <td>
                    @if (b.isExpired) {
                      <span class="badge rejected">Expired</span>
                    } @else if (b.isNearExpiry) {
                      <span class="badge pending">Near Expiry</span>
                    } @else if (!b.isActive) {
                      <span class="badge inactive">Inactive</span>
                    } @else {
                      <span class="badge active">Sellable</span>
                    }
                  </td>
                  <td>
                    <div class="row" style="gap: 6px; flex-wrap: nowrap;">
                      <input
                        type="number"
                        min="0"
                        [ngModel]="editQty[b.batchId] ?? b.availableQuantity"
                        (ngModelChange)="editQty[b.batchId] = $event"
                        style="width: 82px;"
                      />
                      <button type="button" class="btn btn-outline btn-sm" (click)="saveBatchQty(b)">Update</button>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>

        <div class="spacer"></div>

        <div class="card table-wrap">
          <h3>Recent Inventory Transactions</h3>
          <table>
            <thead>
              <tr>
                <th>Date</th>
                <th>Medicine</th>
                <th>Batch #</th>
                <th>Type</th>
                <th>Qty Change</th>
                <th>Notes</th>
              </tr>
            </thead>
            <tbody>
              @for (tx of transactions(); track tx.transactionId) {
                <tr>
                  <td>{{ tx.createdAt | date:'short' }}</td>
                  <td>{{ tx.medicineName }}</td>
                  <td>{{ tx.batchNumber }}</td>
                  <td><span class="badge">{{ tx.transactionType }}</span></td>
                  <td><strong>{{ tx.quantityChange > 0 ? '+' + tx.quantityChange : tx.quantityChange }}</strong></td>
                  <td class="muted">{{ tx.notes }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </div>
  `,
})
export class AdminInventoryComponent implements OnInit {
  private adminService = inject(AdminService);
  private medicineService = inject(MedicineService);
  private toast = inject(ToastService);
  private fb = inject(FormBuilder);

  medicines = signal<Medicine[]>([]);
  batches = signal<MedicineBatch[]>([]);
  alerts = signal<InventoryAlerts | null>(null);
  transactions = signal<InventoryTransaction[]>([]);
  loading = signal(true);
  saving = signal(false);
  editQty: Record<number, number> = {};

  batchForm = this.fb.nonNullable.group({
    medicineId: [0, [Validators.required, Validators.min(1)]],
    batchNumber: ['', Validators.required],
    expiryDate: ['', Validators.required],
    quantity: [50, [Validators.required, Validators.min(1)]],
  });

  ngOnInit(): void {
    this.medicineService.search({ includeInactive: true, pageSize: 100 }).subscribe({
      next: (res) => this.medicines.set(res.items),
    });
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.adminService.getBatches().subscribe({
      next: (list) => {
        this.batches.set(list);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
    this.adminService.getInventoryAlerts().subscribe({ next: (a) => this.alerts.set(a) });
    this.adminService.getInventoryTransactions().subscribe({ next: (t) => this.transactions.set(t) });
  }

  addBatch(): void {
    if (this.batchForm.invalid) return;
    this.saving.set(true);
    this.adminService.addBatch(this.batchForm.getRawValue()).subscribe({
      next: () => {
        this.saving.set(false);
        this.toast.success('Inventory batch added.');
        this.batchForm.patchValue({ batchNumber: '', quantity: 50 });
        this.load();
      },
      error: (err) => {
        this.saving.set(false);
        this.toast.error(err.error?.message || 'Failed to add batch.');
      },
    });
  }

  saveBatchQty(b: MedicineBatch): void {
    const qty = this.editQty[b.batchId] ?? b.availableQuantity;
    this.adminService
      .updateBatch(b.batchId, {
        availableQuantity: qty,
        isActive: b.isActive,
        notes: 'Admin manual batch stock update',
      })
      .subscribe({
        next: () => {
          this.toast.success(`Batch ${b.batchNumber} updated.`);
          this.load();
        },
        error: (err) => this.toast.error(err.error?.message || 'Failed to update batch.'),
      });
  }
}
