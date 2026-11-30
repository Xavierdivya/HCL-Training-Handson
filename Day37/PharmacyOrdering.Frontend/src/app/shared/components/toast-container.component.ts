import { Component, inject } from '@angular/core';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-toast-container',
  standalone: true,
  template: `
    <div class="toast-stack" aria-live="polite">
      @for (msg of toast.messages(); track msg.id) {
        <div class="toast" [class]="'toast toast-' + msg.type">
          <span>{{ msg.text }}</span>
          <button type="button" class="toast-close" (click)="toast.dismiss(msg.id)" aria-label="Dismiss">×</button>
        </div>
      }
    </div>
  `,
  styles: [`
    .toast-stack {
      position: fixed;
      top: 76px;
      right: 20px;
      z-index: 1000;
      display: flex;
      flex-direction: column;
      gap: 10px;
      max-width: 360px;
    }
    .toast {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 12px;
      padding: 12px 16px;
      border-radius: 10px;
      font-size: 14px;
      font-weight: 500;
      box-shadow: 0 8px 24px rgba(0, 0, 0, 0.12);
    }
    .toast-success { background: #0f7b4f; color: #fff; }
    .toast-error { background: #b4372f; color: #fff; }
    .toast-info { background: #172420; color: #fff; }
    .toast-close {
      background: transparent;
      border: none;
      color: inherit;
      font-size: 18px;
      cursor: pointer;
      line-height: 1;
      padding: 0 2px;
    }
  `],
})
export class ToastContainerComponent {
  toast = inject(ToastService);
}
