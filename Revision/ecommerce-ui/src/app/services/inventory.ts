import { computed, effect, inject, Injectable, PLATFORM_ID, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Observable, catchError, finalize, tap, throwError } from 'rxjs';

export interface InventoryItem { productId: number; productName: string; categoryName: string; availableQuantity: number; isActive: boolean; }
export interface InventoryAdjustment { inventoryId: number; productId: number; productName: string; quantityChange: number; quantityAfter: number; reason: string; adjustedBy: string; adjustedAt: string; }
export interface DashboardSummary { totalProducts: number; totalCustomers: number; totalOrders: number; pendingOrders: number; totalInventoryUnits: number; lowStockProducts: number; outOfStockProducts: number; successfulPaymentRevenue: number; }
export interface CategorySales { categoryId: number; categoryName: string; unitsSold: number; revenue: number; }
export interface AdjustmentResult { message: string; inventory: InventoryItem; }

@Injectable({ providedIn: 'root' })
export class InventoryService {
  private readonly http = inject(HttpClient);
  private readonly platformId = inject(PLATFORM_ID);
  private readonly inventoryUrl = 'http://localhost:5259/api/inventory';
  private readonly dashboardUrl = 'http://localhost:5259/api/dashboard';
  readonly items = signal<InventoryItem[]>([]);
  readonly history = signal<InventoryAdjustment[]>([]);
  readonly summary = signal<DashboardSummary | null>(null);
  readonly salesByCategory = signal<CategorySales[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly lowStockThreshold = signal(this.readSavedThreshold());
  readonly lowStockItems = computed(() => this.items().filter(item => item.availableQuantity <= this.lowStockThreshold()));

  constructor() {
    effect(() => {
      if (isPlatformBrowser(this.platformId)) sessionStorage.setItem('inventory-low-stock-threshold', String(this.lowStockThreshold()));
    });
  }

  loadInventory(): Observable<InventoryItem[]> {
    this.loading.set(true);
    return this.http.get<InventoryItem[]>(this.inventoryUrl).pipe(
      tap(items => { this.items.set(items); this.error.set(''); }),
      catchError(error => this.fail<InventoryItem[]>(error, 'Unable to load inventory.')),
      finalize(() => this.loading.set(false))
    );
  }
  loadHistory(productId: number): Observable<InventoryAdjustment[]> {
    return this.http.get<InventoryAdjustment[]>(`${this.inventoryUrl}/${productId}/history`).pipe(
      tap(items => this.history.set(items)), catchError(error => this.fail<InventoryAdjustment[]>(error, 'Unable to load stock adjustment history.'))
    );
  }
  adjustStock(productId: number, quantityChange: number, reason: string): Observable<AdjustmentResult> {
    this.error.set('');
    return this.http.post<AdjustmentResult>(`${this.inventoryUrl}/${productId}/adjustments`, { quantityChange, reason })
      .pipe(catchError(error => this.fail<AdjustmentResult>(error, 'Unable to adjust stock.')));
  }
  loadDashboard(): Observable<DashboardSummary> {
    this.loading.set(true);
    return this.http.get<DashboardSummary>(`${this.dashboardUrl}/summary`, { params: { lowStockThreshold: this.lowStockThreshold() } }).pipe(
      tap(summary => { this.summary.set(summary); this.error.set(''); }),
      catchError(error => this.fail<DashboardSummary>(error, 'Unable to load dashboard statistics.')),
      finalize(() => this.loading.set(false))
    );
  }
  loadSalesByCategory(): Observable<CategorySales[]> {
    return this.http.get<CategorySales[]>(`${this.dashboardUrl}/sales-by-category`).pipe(
      tap(sales => this.salesByCategory.set(sales)), catchError(error => this.fail<CategorySales[]>(error, 'Unable to load category sales.'))
    );
  }
  setLowStockThreshold(value: number): void {
    if (Number.isInteger(value) && value >= 0 && value <= 1_000_000) this.lowStockThreshold.set(value);
  }
  private readSavedThreshold(): number {
    if (!isPlatformBrowser(this.platformId)) return 5;
    try {
      const raw = sessionStorage.getItem('inventory-low-stock-threshold');
      if (raw === null) return 5;
      const saved = Number(raw);
      return Number.isInteger(saved) && saved >= 0 && saved <= 1_000_000 ? saved : 5;
    } catch {
      return 5;
    }
  }
  private fail<T>(error: unknown, message: string): Observable<T> {
    const body = error as { error?: { message?: string } };
    this.error.set(body?.error?.message || message);
    return throwError(() => error);
  }
}
