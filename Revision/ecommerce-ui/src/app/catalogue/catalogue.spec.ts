import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { provideRouter } from '@angular/router';
import { Catalogue } from './catalogue';
import { CatalogService } from '../services/catalog';
import { CartService } from '../services/cart';

describe('Catalogue', () => {
  it('renders the searchable catalogue and product results', async () => {
    await TestBed.configureTestingModule({
      imports: [Catalogue],
      providers: [
        provideRouter([]),
        { provide: CatalogService, useValue: { categories: () => of([]), search: () => of({ items: [{ productId: 1, productName: 'Desk Lamp', description: null, price: 25, stockQuantity: 3, isActive: true, categoryId: 1, categoryName: 'Home' }], page: 1, pageSize: 12, totalCount: 1, totalPages: 1 }) } },
        { provide: CartService, useValue: { cart$: of({ items: [], total: 0 }), refresh: () => of({ items: [], total: 0 }), add: () => of({ items: [], total: 0 }) } }
      ]
    }).compileComponents();
    const fixture = TestBed.createComponent(Catalogue);
    fixture.detectChanges(); await fixture.whenStable(); fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Product catalogue');
    expect(fixture.nativeElement.textContent).toContain('Desk Lamp');
    expect(fixture.nativeElement.querySelector('input[type="search"]')).toBeTruthy();
  });
});
