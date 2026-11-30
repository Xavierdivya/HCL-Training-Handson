import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AdminDashboardStats, InventoryAlerts } from '../../core/models/api.models';
import { AdminService } from '../../core/services/admin.service';

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [RouterLink],
  template: `
    <div class="container">
      <div class="page-head">
        <div>
          <h1>Admin Dashboard</h1>
          <p>Pharmacy operations overview: catalogue, inventory batches, orders, prescriptions, and staff.</p>
        </div>
        <div class="row">
          <a routerLink="/admin/medicines" class="btn btn-sm">Manage Medicines</a>
          <a routerLink="/admin/inventory" class="btn btn-outline btn-sm">Manage Inventory</a>
        </div>
      </div>

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading dashboard metrics...</div>
      } @else if (stats(); as s) {
        <div class="stat-grid">
          <div class="stat-card"><div class="label">Customers</div><div class="value">{{ s.totalCustomers }}</div></div>
          <div class="stat-card"><div class="label">Pharmacists</div><div class="value">{{ s.totalPharmacists }}</div></div>
          <div class="stat-card"><div class="label">Active Medicines</div><div class="value">{{ s.totalMedicines }}</div></div>
          <div class="stat-card"><div class="label">Categories</div><div class="value">{{ s.totalCategories }}</div></div>
          <div class="stat-card"><div class="label">Total Orders</div><div class="value">{{ s.totalOrders }}</div></div>
          <div class="stat-card"><div class="label">Pending Orders</div><div class="value">{{ s.pendingOrders }}</div></div>
          <div class="stat-card"><div class="label">Completed Orders</div><div class="value">{{ s.completedOrders }}</div></div>
          <div class="stat-card"><div class="label">Prescriptions</div><div class="value">{{ s.totalPrescriptions }}</div></div>
          <div class="stat-card"><div class="label">Low-Stock Medicines</div><div class="value">{{ s.lowStockMedicinesCount }}</div></div>
          <div class="stat-card"><div class="label">Near-Expiry Batches</div><div class="value">{{ s.nearExpiryBatchesCount }}</div></div>
          <div class="stat-card"><div class="label">Expired Batches</div><div class="value">{{ s.expiredBatchesCount }}</div></div>
        </div>
      }

      @if (alerts(); as a) {
        <div class="alerts-grid">
          <div class="card">
            <div class="row between" style="margin-bottom: 10px;">
              <h3>Low-Stock Medicines</h3>
              <a routerLink="/admin/inventory" class="btn btn-outline btn-sm">Restock</a>
            </div>
            @if (a.lowStockMedicines.length === 0) {
              <p class="muted">All active medicines are above threshold.</p>
            } @else {
              <table>
                <thead>
                  <tr><th>Medicine</th><th>SKU</th><th class="right">Stock / Min</th></tr>
                </thead>
                <tbody>
                  @for (m of a.lowStockMedicines; track m.medicineId) {
                    <tr>
                      <td>{{ m.name }}</td>
                      <td>{{ m.sku }}</td>
                      <td class="right"><span class="badge pending">{{ m.availableStock }} / {{ m.lowStockThreshold }}</span></td>
                    </tr>
                  }
                </tbody>
              </table>
            }
          </div>

          <div class="card">
            <div class="row between" style="margin-bottom: 10px;">
              <h3>Expiry Watchlist</h3>
              <a routerLink="/admin/inventory" class="btn btn-outline btn-sm">Inspect Batches</a>
            </div>
            @if (a.expiredBatches.length === 0 && a.nearExpiryBatches.length === 0) {
              <p class="muted">No expired or near-expiry batches with remaining quantity.</p>
            } @else {
              <table>
                <thead>
                  <tr><th>Medicine</th><th>Batch</th><th>Expiry</th><th>Status</th></tr>
                </thead>
                <tbody>
                  @for (b of a.expiredBatches; track b.batchId) {
                    <tr>
                      <td>{{ b.medicineName }}</td>
                      <td>{{ b.batchNumber }}</td>
                      <td>{{ b.expiryDate }}</td>
                      <td><span class="badge rejected">Expired ({{ b.availableQuantity }})</span></td>
                    </tr>
                  }
                  @for (b of a.nearExpiryBatches; track b.batchId) {
                    <tr>
                      <td>{{ b.medicineName }}</td>
                      <td>{{ b.batchNumber }}</td>
                      <td>{{ b.expiryDate }}</td>
                      <td><span class="badge pending">Near Expiry ({{ b.availableQuantity }})</span></td>
                    </tr>
                  }
                </tbody>
              </table>
            }
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .alerts-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(340px, 1fr)); gap: 18px; }
  `],
})
export class AdminDashboardComponent implements OnInit {
  private adminService = inject(AdminService);
  stats = signal<AdminDashboardStats | null>(null);
  alerts = signal<InventoryAlerts | null>(null);
  loading = signal(true);

  ngOnInit(): void {
    this.adminService.getAdminDashboard().subscribe({
      next: (s) => {
        this.stats.set(s);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });

    this.adminService.getInventoryAlerts().subscribe({
      next: (a) => this.alerts.set(a),
    });
  }
}
