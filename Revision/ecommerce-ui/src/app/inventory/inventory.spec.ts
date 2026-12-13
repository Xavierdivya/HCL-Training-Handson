import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { Inventory } from './inventory';
import { InventoryItem, InventoryService } from '../services/inventory';

describe('Inventory', () => {
  const store = {
    items: () => [], history: () => [], error: () => '', loading: () => false,
    lowStockThreshold: () => 5,
    loadInventory: vi.fn(() => of([])), loadHistory: vi.fn(() => of([])),
    adjustStock: vi.fn(() => of({ message: 'ok', inventory: {} }))
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [Inventory], providers: [{ provide: InventoryService, useValue: store }] }).compileComponents();
    vi.clearAllMocks();
  });

  it('requires a non-zero adjustment and an explanatory reason', () => {
    const fixture = TestBed.createComponent(Inventory);
    fixture.detectChanges();
    const item: InventoryItem = { productId: 1, productName: 'Phone', categoryName: 'Devices', availableQuantity: 4, isActive: true };
    fixture.componentInstance.selectProduct(item);
    fixture.componentInstance.submitAdjustment();
    expect(fixture.componentInstance.adjustmentForm.invalid).toBe(true);
    expect(store.adjustStock).not.toHaveBeenCalled();
  });

  it('submits a valid adjustment then refreshes stock and history', () => {
    const fixture = TestBed.createComponent(Inventory);
    fixture.detectChanges();
    const item: InventoryItem = { productId: 1, productName: 'Phone', categoryName: 'Devices', availableQuantity: 4, isActive: true };
    fixture.componentInstance.selectProduct(item);
    fixture.componentInstance.adjustmentForm.setValue({ quantityChange: 3, reason: 'New shipment' });
    fixture.componentInstance.submitAdjustment();
    expect(store.adjustStock).toHaveBeenCalledWith(1, 3, 'New shipment');
    expect(store.loadInventory).toHaveBeenCalled();
    expect(store.loadHistory).toHaveBeenCalledWith(1);
  });
});
