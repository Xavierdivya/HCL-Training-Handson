import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { InventoryService } from './inventory';

describe('InventoryService', () => {
  let service: InventoryService;
  let http: HttpTestingController;

  beforeEach(() => {
    sessionStorage.removeItem('inventory-low-stock-threshold');
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(InventoryService);
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => { http.verify(); sessionStorage.removeItem('inventory-low-stock-threshold'); });

  it('loads inventory and updates its signal state', () => {
    service.loadInventory().subscribe();
    http.expectOne('http://localhost:5259/api/inventory').flush([
      { productId: 1, productName: 'Phone', categoryName: 'Electronics', availableQuantity: 3, isActive: true }
    ]);
    expect(service.items()[0].productName).toBe('Phone');
    expect(service.lowStockItems()).toHaveLength(1);
  });

  it('posts a stock adjustment to the API', () => {
    service.adjustStock(4, -2, 'Damaged stock').subscribe(result => expect(result.inventory.availableQuantity).toBe(6));
    const request = http.expectOne('http://localhost:5259/api/inventory/4/adjustments');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ quantityChange: -2, reason: 'Damaged stock' });
    request.flush({ message: 'Inventory adjusted.', inventory: { availableQuantity: 6 } });
  });

  it('updates dashboard signals and persists a valid low stock threshold', () => {
    service.loadDashboard().subscribe();
    http.expectOne(request => request.url.endsWith('/api/dashboard/summary') && request.params.get('lowStockThreshold') === '5')
      .flush({ totalProducts: 2, totalCustomers: 4, totalOrders: 3, pendingOrders: 1, totalInventoryUnits: 7, lowStockProducts: 1, outOfStockProducts: 0, successfulPaymentRevenue: 100 });
    expect(service.summary()?.successfulPaymentRevenue).toBe(100);
    service.setLowStockThreshold(2);
    TestBed.tick();
    expect(service.lowStockThreshold()).toBe(2);
    expect(sessionStorage.getItem('inventory-low-stock-threshold')).toBe('2');
    service.setLowStockThreshold(-1);
    expect(service.lowStockThreshold()).toBe(2);
  });

  it('exposes useful API errors through shared signal state', () => {
    service.loadSalesByCategory().subscribe({ error: () => undefined });
    http.expectOne('http://localhost:5259/api/dashboard/sales-by-category')
      .flush({ message: 'Admin access required.' }, { status: 403, statusText: 'Forbidden' });
    expect(service.error()).toBe('Admin access required.');
  });
});
