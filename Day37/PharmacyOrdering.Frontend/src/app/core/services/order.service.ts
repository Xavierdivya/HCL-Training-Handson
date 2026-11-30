import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreateDeliveryAddressRequest,
  CreateOrderRequest,
  DeliveryAddress,
  Order,
} from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class OrderService {
  private http = inject(HttpClient);
  private url = `${environment.apiUrl}/orders`;

  getAddresses(): Observable<DeliveryAddress[]> {
    return this.http.get<DeliveryAddress[]>(`${this.url}/addresses`);
  }

  addAddress(request: CreateDeliveryAddressRequest): Observable<DeliveryAddress> {
    return this.http.post<DeliveryAddress>(`${this.url}/addresses`, request);
  }

  deleteAddress(addressId: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/addresses/${addressId}`);
  }

  placeOrder(request: CreateOrderRequest): Observable<Order> {
    return this.http.post<Order>(this.url, request);
  }

  attachPrescription(orderId: number, prescriptionId: number): Observable<Order> {
    return this.http.post<Order>(`${this.url}/${orderId}/attach-prescription`, { prescriptionId });
  }

  getMyOrders(): Observable<Order[]> {
    return this.http.get<Order[]>(`${this.url}/my-orders`);
  }

  getMyOrderById(id: number): Observable<Order> {
    return this.http.get<Order>(`${this.url}/my-orders/${id}`);
  }

  cancelOrder(id: number): Observable<void> {
    return this.http.put<void>(`${this.url}/${id}/cancel`, {});
  }
}
