import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { Role, UserSummary } from '../../core/models/api.models';
import { AdminService } from '../../core/services/admin.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-admin-users',
  standalone: true,
  imports: [DatePipe, FormsModule, ReactiveFormsModule],
  template: `
    <div class="container">
      <div class="page-head">
        <div>
          <h1>User &amp; Staff Management</h1>
          <p>View customers and pharmacists, create pharmacist accounts, and activate or deactivate users.</p>
        </div>

        <select [(ngModel)]="roleFilter" (ngModelChange)="load()" style="width: 190px;">
          <option value="">All Roles</option>
          <option value="Customer">Customers</option>
          <option value="Pharmacist">Pharmacists</option>
          <option value="Admin">Admins</option>
        </select>
      </div>

      <div class="card">
        <h3>Register New Pharmacist Account</h3>
        <form [formGroup]="form" (ngSubmit)="createPharmacist()" class="form-grid" style="margin-top: 12px;">
          <div class="field">
            <label>Full Name</label>
            <input type="text" formControlName="fullName" placeholder="Dr. Alex Morgan" />
          </div>
          <div class="field">
            <label>Email</label>
            <input type="email" formControlName="email" placeholder="alex.pharm@pharmacy.local" />
          </div>
          <div class="field">
            <label>Phone (Optional)</label>
            <input type="tel" formControlName="phoneNumber" />
          </div>
          <div class="field">
            <label>Initial Password</label>
            <input type="password" formControlName="password" placeholder="Min 8 chars, upper, lower, digit, symbol" />
          </div>
          <div class="field full">
            <button type="submit" class="btn btn-sm" [disabled]="form.invalid || saving()">
              {{ saving() ? 'Creating...' : 'Create Pharmacist' }}
            </button>
          </div>
        </form>
      </div>

      <div class="spacer"></div>

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading users...</div>
      } @else {
        <div class="card table-wrap">
          <table>
            <thead>
              <tr>
                <th>Name</th>
                <th>Email</th>
                <th>Role</th>
                <th>Status</th>
                <th>Created</th>
                <th class="right">Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (u of users(); track u.userId) {
                <tr>
                  <td><strong>{{ u.fullName }}</strong></td>
                  <td>{{ u.email }}</td>
                  <td>
                    <select
                      [ngModel]="u.role"
                      (ngModelChange)="changeRole(u, $event)"
                      style="width: 135px;"
                    >
                      <option value="Customer">Customer</option>
                      <option value="Pharmacist">Pharmacist</option>
                      <option value="Admin">Admin</option>
                    </select>
                  </td>
                  <td>
                    <span class="badge" [class]="u.isActive ? 'active' : 'inactive'">
                      {{ u.isActive ? 'Active' : 'Deactivated' }}
                    </span>
                  </td>
                  <td>{{ u.createdAt | date:'mediumDate' }}</td>
                  <td class="right">
                    <button
                      type="button"
                      class="btn btn-sm"
                      [class.btn-danger]="u.isActive"
                      [class.btn-outline]="!u.isActive"
                      (click)="toggleActive(u)"
                    >
                      {{ u.isActive ? 'Deactivate' : 'Activate' }}
                    </button>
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
export class AdminUsersComponent implements OnInit {
  private adminService = inject(AdminService);
  private toast = inject(ToastService);
  private fb = inject(FormBuilder);

  users = signal<UserSummary[]>([]);
  loading = signal(true);
  saving = signal(false);
  roleFilter = '';

  form = this.fb.nonNullable.group({
    fullName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    phoneNumber: [''],
    password: ['', [Validators.required, Validators.minLength(8)]],
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    const filter = this.roleFilter ? (this.roleFilter as Role) : undefined;
    this.adminService.getUsers(filter).subscribe({
      next: (list) => {
        this.users.set(list);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  createPharmacist(): void {
    if (this.form.invalid) return;
    this.saving.set(true);
    this.adminService.createPharmacist(this.form.getRawValue()).subscribe({
      next: (user) => {
        this.saving.set(false);
        this.toast.success(`Pharmacist account created for ${user.fullName}.`);
        this.form.reset({ fullName: '', email: '', phoneNumber: '', password: '' });
        this.load();
      },
      error: (err) => {
        this.saving.set(false);
        this.toast.error(err.error?.message || 'Failed to create pharmacist.');
      },
    });
  }

  toggleActive(u: UserSummary): void {
    this.adminService.updateUserStatus(u.userId, !u.isActive).subscribe({
      next: (updated) => {
        this.toast.success(`${updated.fullName} is now ${updated.isActive ? 'active' : 'deactivated'}.`);
        this.load();
      },
      error: (err) => this.toast.error(err.error?.message || 'Unable to update user status.'),
    });
  }

  changeRole(u: UserSummary, role: Role): void {
    if (role === u.role) return;
    this.adminService.assignUserRole(u.userId, role).subscribe({
      next: (updated) => {
        this.toast.success(`${updated.fullName} role changed to ${updated.role}.`);
        this.load();
      },
      error: (err) => {
        this.toast.error(err.error?.message || 'Unable to assign role.');
        this.load();
      },
    });
  }
}
