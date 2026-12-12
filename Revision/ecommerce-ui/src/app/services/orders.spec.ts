import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { OrdersService } from './orders';

describe('OrdersService', () => {
  let service: OrdersService; let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [OrdersService, provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(OrdersService); http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());
  it('submits address and payment method without trusting client totals or lines', () => {
    const request = { street: '12 Main St', city: 'Pune', state: 'MH', postalCode: '411001', paymentMethod: 'UPI' as const };
    service.checkout(request).subscribe(order => expect(order.payment?.status).toBe('Success'));
    const req = http.expectOne('http://localhost:5259/api/orders/checkout');
    expect(req.request.method).toBe('POST'); expect(req.request.body).toEqual(request);
    req.flush({ orderId: 21, orderDate: null, status: 'Pending', total: 40, address: null, items: [], payment: { method: 'UPI', status: 'Success', amount: 40 } });
  });
  it('requests order history, details, cancellation and status changes', () => {
    service.history().subscribe(); http.expectOne('http://localhost:5259/api/orders').flush([]);
    service.get(21).subscribe(); http.expectOne('http://localhost:5259/api/orders/21').flush({ orderId: 21 });
    service.cancel(21).subscribe(); const cancel = http.expectOne('http://localhost:5259/api/orders/21/cancel');
    expect(cancel.request.method).toBe('POST'); cancel.flush({ orderId: 21 });
    service.updateStatus(21, 'Confirmed').subscribe(); const status = http.expectOne('http://localhost:5259/api/orders/21/status');
    expect(status.request.method).toBe('PATCH'); expect(status.request.body).toEqual({ status: 'Confirmed' }); status.flush({ message: 'ok' });
  });
});
