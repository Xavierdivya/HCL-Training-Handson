import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { provideRouter } from '@angular/router';
import { ShoppingCart } from './cart';
import { CartService } from '../services/cart';

describe('ShoppingCart', () => {
  it('renders a customer cart line and total', async () => {
    const cart = { items: [{ productId: 2, productName: 'Coffee', unitPrice: 10, stockQuantity: 4, quantity: 2, lineTotal: 20 }], total: 20 };
    await TestBed.configureTestingModule({
      imports: [ShoppingCart],
      providers: [provideRouter([]), { provide: CartService, useValue: { cart$: of(cart), refresh: () => of(cart), update: () => of(cart), remove: () => of(cart) } }]
    }).compileComponents();
    const fixture = TestBed.createComponent(ShoppingCart);
    fixture.detectChanges(); await fixture.whenStable(); fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Coffee');
    expect(fixture.nativeElement.textContent).toContain('Cart total');
  });
});
