import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface CheckoutRequest {
  street: string; city: string; state: string; postalCode: string;
  paymentMethod: 'COD' | 'NetBanking' | 'Card' | 'UPI';
}
export interface OrderItem {
  productId: number; productName: string; quantity: number; unitPrice: number; lineTotal: number;
}
export interface OrderAddress { street: string; city: string; state: string; postalCode: string; }
export interface OrderPayment { method: string; status: string; amount: number; }
export interface OrderData {
  orderId: number; orderDate: string | null; status: string; total: number;
  address: OrderAddress | null; items: OrderItem[]; payment: OrderPayment | null;
}

@Injectable({ providedIn: 'root' })
export class OrdersService {
  private http = inject(HttpClient);
  private readonly url = 'http://localhost:5259/api/orders';
  checkout(request: CheckoutRequest): Observable<OrderData> { return this.http.post<OrderData>(`${this.url}/checkout`, request); }
  history(): Observable<OrderData[]> { return this.http.get<OrderData[]>(this.url); }
  get(id: number): Observable<OrderData> { return this.http.get<OrderData>(`${this.url}/${id}`); }
  cancel(id: number): Observable<OrderData> { return this.http.post<OrderData>(`${this.url}/${id}/cancel`, {}); }
  updateStatus(id: number, status: string): Observable<{ message: string }> { return this.http.patch<{ message: string }>(`${this.url}/${id}/status`, { status }); }
}
