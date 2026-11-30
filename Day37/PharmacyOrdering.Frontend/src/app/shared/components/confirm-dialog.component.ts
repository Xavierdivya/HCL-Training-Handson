import { Component, EventEmitter, Input, Output } from '@angular/core';

@Component({
  selector: 'app-confirm-dialog',
  standalone: true,
  template: `
    @if (open) {
      <div class="dialog-backdrop" role="dialog" aria-modal="true">
        <div class="dialog-card">
          <h3>{{ title }}</h3>
          <p class="muted">{{ message }}</p>
          <div class="dialog-actions">
            <button type="button" class="btn btn-outline btn-sm" (click)="cancelled.emit()">Cancel</button>
            <button type="button" class="btn btn-sm" [class.btn-danger]="danger" (click)="confirmed.emit()">
              {{ confirmText }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
  styles: [`
    .dialog-backdrop {
      position: fixed;
      inset: 0;
      background: rgba(23, 36, 32, 0.45);
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 16px;
      z-index: 1100;
    }
    .dialog-card {
      background: #fff;
      border-radius: 12px;
      padding: 22px;
      max-width: 420px;
      width: 100%;
      box-shadow: 0 18px 40px rgba(0, 0, 0, 0.18);
    }
    .dialog-actions {
      display: flex;
      justify-content: flex-end;
      gap: 10px;
      margin-top: 18px;
    }
  `],
})
export class ConfirmDialogComponent {
  @Input() open = false;
  @Input() title = 'Confirm Action';
  @Input() message = 'Are you sure you want to continue?';
  @Input() confirmText = 'Confirm';
  @Input() danger = false;
  @Output() confirmed = new EventEmitter<void>();
  @Output() cancelled = new EventEmitter<void>();
}
