import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Category } from '../../core/models/api.models';
import { CategoryService } from '../../core/services/category.service';
import { ToastService } from '../../core/services/toast.service';
import { ConfirmDialogComponent } from '../../shared/components/confirm-dialog.component';

@Component({
  selector: 'app-admin-categories',
  standalone: true,
  imports: [ReactiveFormsModule, ConfirmDialogComponent],
  template: `
    <div class="container">
      <div class="page-head">
        <div>
          <h1>Category Management</h1>
          <p>Add, edit, or safely remove pharmacy product categories.</p>
        </div>
      </div>

      <div class="card">
        <h3>{{ editingId() ? 'Edit Category' : 'Add New Category' }}</h3>
        <form [formGroup]="form" (ngSubmit)="save()" class="form-grid" style="margin-top: 12px;">
          <div class="field">
            <label>Category Name</label>
            <input type="text" formControlName="name" placeholder="e.g. Pain Relief" />
          </div>
          <div class="field">
            <label>Icon Key</label>
            <input type="text" formControlName="iconName" placeholder="pill" />
          </div>
          <div class="field full">
            <label>Description</label>
            <textarea formControlName="description"></textarea>
          </div>
          <div class="field full">
            <label class="row"><input type="checkbox" formControlName="isActive" /> Active Category</label>
          </div>
          <div class="row">
            <button type="submit" class="btn btn-sm" [disabled]="form.invalid || saving()">
              {{ saving() ? 'Saving...' : (editingId() ? 'Update Category' : 'Create Category') }}
            </button>
            @if (editingId()) {
              <button type="button" class="btn btn-outline btn-sm" (click)="cancelEdit()">Cancel</button>
            }
          </div>
        </form>
      </div>

      <div class="spacer"></div>

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading categories...</div>
      } @else {
        <div class="card table-wrap">
          <table>
            <thead>
              <tr>
                <th>Name</th>
                <th>Description</th>
                <th>Medicines</th>
                <th>Status</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (c of categories(); track c.categoryId) {
                <tr>
                  <td><strong>{{ c.name }}</strong></td>
                  <td class="muted">{{ c.description }}</td>
                  <td>{{ c.medicineCount }}</td>
                  <td><span class="badge" [class]="c.isActive ? 'active' : 'inactive'">{{ c.isActive ? 'Active' : 'Inactive' }}</span></td>
                  <td class="right actions">
                    <button type="button" class="btn btn-outline btn-sm" (click)="edit(c)">Edit</button>
                    <button type="button" class="btn btn-danger btn-sm" (click)="pendingDelete.set(c)">Delete</button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }

      <app-confirm-dialog
        [open]="!!pendingDelete()"
        title="Delete Category"
        [message]="'Delete category ' + (pendingDelete()?.name || '') + '? Categories with assigned medicines cannot be deleted.'"
        confirmText="Delete"
        [danger]="true"
        (confirmed)="confirmDelete()"
        (cancelled)="pendingDelete.set(null)"
      />
    </div>
  `,
})
export class AdminCategoriesComponent implements OnInit {
  private categoryService = inject(CategoryService);
  private toast = inject(ToastService);
  private fb = inject(FormBuilder);

  categories = signal<Category[]>([]);
  loading = signal(true);
  saving = signal(false);
  editingId = signal<number | null>(null);
  pendingDelete = signal<Category | null>(null);

  form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    description: [''],
    iconName: ['pill'],
    isActive: [true],
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.categoryService.getAll(true).subscribe({
      next: (list) => {
        this.categories.set(list);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  edit(c: Category): void {
    this.editingId.set(c.categoryId);
    this.form.patchValue({
      name: c.name,
      description: c.description,
      iconName: c.iconName,
      isActive: c.isActive,
    });
  }

  cancelEdit(): void {
    this.editingId.set(null);
    this.form.reset({ name: '', description: '', iconName: 'pill', isActive: true });
  }

  save(): void {
    if (this.form.invalid) return;
    this.saving.set(true);
    const payload = this.form.getRawValue();
    const id = this.editingId();
    const req$ = id ? this.categoryService.update(id, payload) : this.categoryService.create(payload);

    req$.subscribe({
      next: () => {
        this.saving.set(false);
        this.toast.success(id ? 'Category updated.' : 'Category created.');
        this.cancelEdit();
        this.load();
      },
      error: (err) => {
        this.saving.set(false);
        this.toast.error(err.error?.message || 'Failed to save category.');
      },
    });
  }

  confirmDelete(): void {
    const c = this.pendingDelete();
    if (!c) return;
    this.pendingDelete.set(null);
    this.categoryService.delete(c.categoryId).subscribe({
      next: () => {
        this.toast.success('Category deleted.');
        this.load();
      },
      error: (err) => this.toast.error(err.error?.message || 'Cannot delete category.'),
    });
  }
}
