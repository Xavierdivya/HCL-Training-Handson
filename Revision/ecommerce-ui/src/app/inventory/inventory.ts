import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { InventoryItem, InventoryService } from '../services/inventory';

@Component({ selector: 'app-inventory', standalone: true, imports: [CommonModule, ReactiveFormsModule], templateUrl: './inventory.html', styleUrl: './inventory.css', changeDetection: ChangeDetectionStrategy.OnPush })
export class Inventory implements OnInit {
  readonly store = inject(InventoryService);
  readonly selectedProduct = signal<InventoryItem | null>(null);
  readonly submitting = signal(false);
  readonly adjustmentForm = new FormGroup({
    quantityChange: new FormControl(0, { nonNullable: true, validators: [Validators.required, Validators.min(-1_000_000), Validators.max(1_000_000), control => control.value === 0 ? { nonZero: true } : null] }),
    reason: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(3), Validators.maxLength(250)] })
  });
  ngOnInit(): void { this.refresh(); }
  refresh(): void { this.store.loadInventory().subscribe({ error: () => undefined }); }
  selectProduct(item: InventoryItem): void {
    this.selectedProduct.set(item);
    this.adjustmentForm.reset({ quantityChange: 0, reason: '' });
    this.store.loadHistory(item.productId).subscribe({ error: () => undefined });
  }
  submitAdjustment(): void {
    const item = this.selectedProduct();
    if (!item || this.adjustmentForm.invalid || this.submitting()) { this.adjustmentForm.markAllAsTouched(); return; }
    const { quantityChange, reason } = this.adjustmentForm.getRawValue();
    this.submitting.set(true);
    this.store.adjustStock(item.productId, quantityChange, reason).subscribe({
      next: () => {
        this.adjustmentForm.reset({ quantityChange: 0, reason: '' });
        this.refresh();
        this.store.loadHistory(item.productId).subscribe({ error: () => undefined });
        this.submitting.set(false);
      },
      error: () => this.submitting.set(false)
    });
  }
}
