import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CartService } from './cart';

describe('CartService', () => {
  let service: CartService; let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [CartService, provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(CartService); http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());
  it('posts new items and publishes returned cart state', () => {
    let observedTotal = -1; service.cart$.subscribe(cart => observedTotal = cart.total);
    service.add(4, 2).subscribe();
    const req = http.expectOne('http://localhost:5259/api/cart/items');
    expect(req.request.method).toBe('POST'); expect(req.request.body).toEqual({ productId: 4, quantity: 2 });
    req.flush({ items: [], total: 25 });
    expect(observedTotal).toBe(25);
  });
  it('updates and removes using the customer cart endpoints', () => {
    service.update(4, 3).subscribe();
    const update = http.expectOne('http://localhost:5259/api/cart/items/4');
    expect(update.request.method).toBe('PUT'); update.flush({ items: [], total: 0 });
    service.remove(4).subscribe();
    const remove = http.expectOne('http://localhost:5259/api/cart/items/4');
    expect(remove.request.method).toBe('DELETE'); remove.flush({ items: [], total: 0 });
  });
});
