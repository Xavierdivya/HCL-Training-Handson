import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Prescription } from '../../core/models/api.models';
import { PrescriptionService } from '../../core/services/prescription.service';
import { ToastService } from '../../core/services/toast.service';
import { StatusLabelPipe } from '../../shared/pipes/status-label.pipe';

@Component({
  selector: 'app-prescriptions',
  standalone: true,
  imports: [DatePipe, FormsModule, StatusLabelPipe],
  template: `
    <div class="container">
      <div class="page-head">
        <div>
          <h1>My Prescriptions</h1>
          <p>Upload prescriptions (PDF, JPG, JPEG, PNG) securely and track pharmacist verification status.</p>
        </div>
      </div>

      <div class="card">
        <h3>Upload New Prescription</h3>
        <p class="hint">Supported formats: PDF, JPG, JPEG, PNG (max 5 MB). Documents are stored privately for pharmacist review only.</p>
        <div class="form-grid" style="margin-top: 12px;">
          <div class="field">
            <label>Prescription File</label>
            <input type="file" accept=".pdf,.jpg,.jpeg,.png" (change)="onFileSelected($event)" />
          </div>
          <div class="field">
            <label>Reference / Clinic Note (Optional)</label>
            <input type="text" [(ngModel)]="patientNotes" placeholder="e.g. Clinic visit Nov 2026" />
          </div>
        </div>
        <button type="button" class="btn btn-sm" [disabled]="!selectedFile || uploading()" (click)="upload()">
          {{ uploading() ? 'Uploading...' : 'Upload Prescription' }}
        </button>
      </div>

      <div class="spacer"></div>

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading prescriptions...</div>
      } @else if (prescriptions().length === 0) {
        <div class="empty">You have not uploaded any prescriptions yet.</div>
      } @else {
        <div class="card table-wrap">
          <table>
            <thead>
              <tr>
                <th>Reference</th>
                <th>Document</th>
                <th>Uploaded</th>
                <th>Status</th>
                <th>Pharmacist Notes / Reason</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (rx of prescriptions(); track rx.prescriptionId) {
                <tr>
                  <td><strong>{{ rx.referenceNumber }}</strong></td>
                  <td>{{ rx.originalFileName }}</td>
                  <td>{{ rx.uploadedAt | date:'medium' }}</td>
                  <td>
                    <span class="badge" [class]="rx.status.toLowerCase()">{{ rx.status | statusLabel }}</span>
                  </td>
                  <td>
                    @if (rx.rejectionReason) {
                      <div style="color: var(--danger); font-size: 13px;">{{ rx.rejectionReason }}</div>
                    }
                    @if (rx.pharmacistNotes) {
                      <div class="muted" style="font-size: 13px;">{{ rx.pharmacistNotes }}</div>
                    }
                    @if (rx.reviewedByName) {
                      <div class="hint">Reviewed by {{ rx.reviewedByName }}</div>
                    }
                  </td>
                  <td class="right">
                    <button type="button" class="btn btn-outline btn-sm" (click)="viewFile(rx)">View File</button>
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
export class PrescriptionsComponent implements OnInit {
  private prescriptionService = inject(PrescriptionService);
  private toast = inject(ToastService);

  prescriptions = signal<Prescription[]>([]);
  loading = signal(true);
  uploading = signal(false);
  selectedFile: File | null = null;
  patientNotes = '';

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.prescriptionService.getMyPrescriptions().subscribe({
      next: (list) => {
        this.prescriptions.set(list);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selectedFile = input.files?.[0] ?? null;
  }

  upload(): void {
    if (!this.selectedFile) return;
    this.uploading.set(true);
    this.prescriptionService.upload(this.selectedFile, this.patientNotes).subscribe({
      next: (rx) => {
        this.uploading.set(false);
        this.selectedFile = null;
        this.patientNotes = '';
        this.prescriptions.update((list) => [rx, ...list]);
        this.toast.success(`Prescription ${rx.referenceNumber} uploaded.`);
      },
      error: (err) => {
        this.uploading.set(false);
        this.toast.error(err.error?.message || 'Upload failed.');
      },
    });
  }

  viewFile(rx: Prescription): void {
    this.prescriptionService.downloadFile(rx.prescriptionId).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        window.open(url, '_blank', 'noopener');
      },
      error: () => this.toast.error('Unable to open prescription document.'),
    });
  }
}
