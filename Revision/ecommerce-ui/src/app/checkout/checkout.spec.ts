import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';
import { vi } from 'vitest';
import { Cart, CartService } from '../services/cart';
import { OrdersService } from '../services/orders';
import { Checkout } from './checkout';

describe('Checkout', () => {
  const cartState = new BehaviorSubject<Cart>({ items: [{ productId: 1, productName: 'Book', unitPrice: 20, stockQuantity: 4, quantity: 2, lineTotal: 40 }], total: 40 });
  let checkoutApi: { checkout: ReturnType<typeof vi.fn> };

  async function createComponent() {
    checkoutApi = { checkout: vi.fn().mockReturnValue(of({ orderId: 12 })) };
    await TestBed.configureTestingModule({
      imports: [Checkout], providers: [provideRouter([]),
        { provide: CartService, useValue: { cart$: cartState.asObservable(), refresh: () => of(cartState.value) } },
        { provide: OrdersService, useValue: checkoutApi }]
    }).compileComponents();
    const fixture = TestBed.createComponent(Checkout);
    fixture.detectChanges(); await fixture.whenStable(); fixture.detectChanges();
    return fixture;
  }
  beforeEach(() => cartState.next({ items: [{ productId: 1, productName: 'Book', unitPrice: 20, stockQuantity: 4, quantity: 2, lineTotal: 40 }], total: 40 }));

  it('validates required fields and the combined address length', async () => {
    const fixture = await createComponent(); const component = fixture.componentInstance;
    component.submit();
    expect(component.form.invalid).toBe(true); expect(checkoutApi.checkout).not.toHaveBeenCalled();
    component.form.controls.address.controls.streetLines.at(0).setValue('x'.repeat(140));
    component.addStreetLine(); component.streetLines.at(1).setValue('y'.repeat(20));
    expect(component.form.controls.address.hasError('streetTooLong')).toBe(true);
  });

  it('sends validated checkout data and routes to order confirmation on success', async () => {
    const fixture = await createComponent(); const component = fixture.componentInstance;
    component.streetLines.at(0).setValue('12 Main Road');
    component.form.controls.address.controls.city.setValue('Pune');
    component.form.controls.address.controls.state.setValue('Maharashtra');
    component.form.controls.address.controls.postalCode.setValue('411001');
    component.form.controls.paymentMethod.setValue('UPI');
    const router = TestBed.inject(Router); const navigateSpy = vi.spyOn(router, 'navigate');
    component.submit();
    expect(checkoutApi.checkout).toHaveBeenCalledWith({ street: '12 Main Road', city: 'Pune', state: 'Maharashtra', postalCode: '411001', paymentMethod: 'UPI' });
    expect(navigateSpy).toHaveBeenCalledWith(['/order-confirmation', 12]);
  });

  it('shows payment failures and clears its loading state', async () => {
    const fixture = await createComponent(); const component = fixture.componentInstance;
    component.streetLines.at(0).setValue('12 Main Road');
    component.form.controls.address.controls.city.setValue('Pune');
    component.form.controls.address.controls.state.setValue('Maharashtra');
    component.form.controls.address.controls.postalCode.setValue('411001');
    checkoutApi.checkout.mockReturnValue(throwError(() => ({ status: 402, error: { message: 'Payment declined.' } })));
    component.submit();
    expect(component.error).toBe('Payment declined.'); expect(component.loading).toBe(false);
  });
});
