import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { provideRouter } from '@angular/router';
import { Dashboard } from './dashboard';
import { InventoryService } from '../services/inventory';

describe('Dashboard', () => {
  const store = {
    loading: () => false,
    error: () => '',
    lowStockThreshold: () => 5,
    summary: () => ({ totalProducts: 5, totalCustomers: 2, totalOrders: 3, pendingOrders: 1, totalInventoryUnits: 12, lowStockProducts: 1, outOfStockProducts: 0, successfulPaymentRevenue: 250 }),
    salesByCategory: () => [{ categoryId: 1, categoryName: 'Books', unitsSold: 2, revenue: 250 }],
    loadDashboard: vi.fn(() => of({})),
    loadSalesByCategory: vi.fn(() => of([])),
    setLowStockThreshold: vi.fn()
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [Dashboard], providers: [provideRouter([]), { provide: InventoryService, useValue: store }] }).compileComponents();
  });

  it('renders admin statistics and category sales', () => {
    const fixture = TestBed.createComponent(Dashboard);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('12');
    expect(fixture.nativeElement.textContent).toContain('Successful payments');
    expect(fixture.nativeElement.textContent).toContain('Books');
    expect(store.loadDashboard).toHaveBeenCalled();
  });

  it('computes chart scaling from the highest category revenue', () => {
    const fixture = TestBed.createComponent(Dashboard);
    expect(fixture.componentInstance.highestCategoryRevenue()).toBe(250);
  });
});
