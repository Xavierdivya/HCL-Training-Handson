import { Component, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Category, Medicine } from '../../core/models/api.models';
import { CategoryService } from '../../core/services/category.service';
import { MedicineService } from '../../core/services/medicine.service';
import { ToastService } from '../../core/services/toast.service';
import { ConfirmDialogComponent } from '../../shared/components/confirm-dialog.component';

@Component({
  selector: 'app-admin-medicines',
  standalone: true,
  imports: [CurrencyPipe, ReactiveFormsModule, ConfirmDialogComponent],
  template: `
    <div class="container">
      <div class="page-head">
        <div>
          <h1>Medicine Management</h1>
          <p>Add, edit, upload product images, set Rx flags, and deactivate medicines.</p>
        </div>
      </div>

      <div class="card">
        <h3>{{ editingId() ? 'Edit Medicine' : 'Add New Medicine' }}</h3>
        <form [formGroup]="form" (ngSubmit)="save()" class="form-grid" style="margin-top: 12px;">
          <div class="field">
            <label>Medicine Name</label>
            <input type="text" formControlName="name" />
          </div>
          <div class="field">
            <label>Generic Name</label>
            <input type="text" formControlName="genericName" />
          </div>
          <div class="field">
            <label>Brand Name</label>
            <input type="text" formControlName="brandName" />
          </div>
          <div class="field">
            <label>SKU</label>
            <input type="text" formControlName="sku" />
          </div>
          <div class="field">
            <label>Category</label>
            <select formControlName="categoryId">
              <option [ngValue]="0" disabled>Select category</option>
              @for (c of categories(); track c.categoryId) {
                <option [ngValue]="c.categoryId">{{ c.name }}</option>
              }
            </select>
          </div>
          <div class="field">
            <label>Unit Price ($)</label>
            <input type="number" step="0.01" min="0.01" formControlName="price" />
          </div>
          <div class="field">
            <label>Low-Stock Threshold</label>
            <input type="number" min="0" formControlName="lowStockThreshold" />
          </div>
          <div class="field">
            <label>Product Image (Optional)</label>
            <input type="file" accept=".jpg,.jpeg,.png,.webp" (change)="onImagePicked($event)" />
          </div>
          <div class="field full">
            <label>Description</label>
            <textarea formControlName="description"></textarea>
          </div>
          <div class="field full row" style="gap: 18px;">
            <label class="row"><input type="checkbox" formControlName="isPrescriptionRequired" /> Prescription Required (Rx)</label>
            <label class="row"><input type="checkbox" formControlName="requiresSpecialAuthorization" /> Special Auth Only</label>
            <label class="row"><input type="checkbox" formControlName="isFeatured" /> Featured</label>
            <label class="row"><input type="checkbox" formControlName="isPopular" /> Popular</label>
            <label class="row"><input type="checkbox" formControlName="isActive" /> Active</label>
          </div>
          <div class="row">
            <button type="submit" class="btn btn-sm" [disabled]="form.invalid || saving()">
              {{ saving() ? 'Saving...' : (editingId() ? 'Update Medicine' : 'Add Medicine') }}
            </button>
            @if (editingId()) {
              <button type="button" class="btn btn-outline btn-sm" (click)="resetForm()">Cancel</button>
            }
          </div>
        </form>
      </div>

      <div class="spacer"></div>

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading medicines...</div>
      } @else {
        <div class="card table-wrap">
          <table>
            <thead>
              <tr>
                <th>Name / Generic</th>
                <th>SKU</th>
                <th>Category</th>
                <th>Price</th>
                <th>Stock</th>
                <th>Type</th>
                <th>Status</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (m of medicines(); track m.medicineId) {
                <tr>
                  <td>
                    <strong>{{ m.name }}</strong>
                    <div class="hint">{{ m.genericName }} · {{ m.brandName }}</div>
                  </td>
                  <td>{{ m.sku }}</td>
                  <td>{{ m.categoryName }}</td>
                  <td>{{ m.price | currency:'USD':'symbol':'1.2-2' }}</td>
                  <td>{{ m.availableStock }}</td>
                  <td>
                    <span class="badge" [class]="m.isPrescriptionRequired ? 'rx' : 'otc'">
                      {{ m.requiresSpecialAuthorization ? 'Special Auth' : (m.isPrescriptionRequired ? 'Rx' : 'OTC') }}
                    </span>
                  </td>
                  <td><span class="badge" [class]="m.isActive ? 'active' : 'inactive'">{{ m.isActive ? 'Active' : 'Inactive' }}</span></td>
                  <td class="right actions">
                    <button type="button" class="btn btn-outline btn-sm" (click)="edit(m)">Edit</button>
                    <button type="button" class="btn btn-danger btn-sm" (click)="pendingDelete.set(m)">Delete</button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }

      <app-confirm-dialog
        [open]="!!pendingDelete()"
        title="Delete or Deactivate Medicine"
        [message]="'Remove or deactivate ' + (pendingDelete()?.name || '') + '? Medicines referenced by orders will be deactivated.'"
        confirmText="Proceed"
        [danger]="true"
        (confirmed)="confirmDelete()"
        (cancelled)="pendingDelete.set(null)"
      />
    </div>
  `,
})
export class AdminMedicinesComponent implements OnInit {
  private medicineService = inject(MedicineService);
  private categoryService = inject(CategoryService);
  private toast = inject(ToastService);
  private fb = inject(FormBuilder);

  medicines = signal<Medicine[]>([]);
  categories = signal<Category[]>([]);
  loading = signal(true);
  saving = signal(false);
  editingId = signal<number | null>(null);
  pendingDelete = signal<Medicine | null>(null);
  selectedImage: File | null = null;

  form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    genericName: ['', Validators.required],
    brandName: ['', Validators.required],
    description: [''],
    categoryId: [0, [Validators.required, Validators.min(1)]],
    sku: ['', Validators.required],
    price: [10, [Validators.required, Validators.min(0.01)]],
    isPrescriptionRequired: [false],
    requiresSpecialAuthorization: [false],
    isFeatured: [false],
    isPopular: [false],
    isActive: [true],
    lowStockThreshold: [10, [Validators.min(0)]],
  });

  ngOnInit(): void {
    this.categoryService.getAll(true).subscribe({
      next: (cats) => this.categories.set(cats),
    });
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.medicineService.search({ includeInactive: true, pageSize: 100 }).subscribe({
      next: (res) => {
        this.medicines.set(res.items);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  onImagePicked(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selectedImage = input.files?.[0] ?? null;
  }

  edit(m: Medicine): void {
    this.editingId.set(m.medicineId);
    this.selectedImage = null;
    this.form.patchValue({
      name: m.name,
      genericName: m.genericName,
      brandName: m.brandName,
      description: m.description,
      categoryId: m.categoryId,
      sku: m.sku,
      price: m.price,
      isPrescriptionRequired: m.isPrescriptionRequired,
      requiresSpecialAuthorization: m.requiresSpecialAuthorization,
      isFeatured: m.isFeatured,
      isPopular: m.isPopular,
      isActive: m.isActive,
      lowStockThreshold: m.lowStockThreshold,
    });
  }

  resetForm(): void {
    this.editingId.set(null);
    this.selectedImage = null;
    this.form.reset({
      name: '',
      genericName: '',
      brandName: '',
      description: '',
      categoryId: 0,
      sku: '',
      price: 10,
      isPrescriptionRequired: false,
      requiresSpecialAuthorization: false,
      isFeatured: false,
      isPopular: false,
      isActive: true,
      lowStockThreshold: 10,
    });
  }

  save(): void {
    if (this.form.invalid) return;
    this.saving.set(true);
    const payload = this.form.getRawValue();
    const id = this.editingId();
    const req$ = id ? this.medicineService.update(id, payload) : this.medicineService.create(payload);

    req$.subscribe({
      next: (med) => {
        if (this.selectedImage) {
          this.medicineService.uploadImage(med.medicineId, this.selectedImage).subscribe({
            next: () => this.finishSave(id),
            error: (err) => {
              this.saving.set(false);
              this.toast.error(err.error?.message || 'Saved medicine, but image upload failed.');
              this.load();
            },
          });
        } else {
          this.finishSave(id);
        }
      },
      error: (err) => {
        this.saving.set(false);
        this.toast.error(err.error?.message || 'Failed to save medicine.');
      },
    });
  }

  private finishSave(id: number | null): void {
    this.saving.set(false);
    this.toast.success(id ? 'Medicine updated.' : 'Medicine created.');
    this.resetForm();
    this.load();
  }

  confirmDelete(): void {
    const m = this.pendingDelete();
    if (!m) return;
    this.pendingDelete.set(null);
    this.medicineService.deleteOrDeactivate(m.medicineId).subscribe({
      next: () => {
        this.toast.success('Medicine removed or deactivated.');
        this.load();
      },
      error: (err) => this.toast.error(err.error?.message || 'Unable to delete medicine.'),
    });
  }
}
