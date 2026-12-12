import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap } from 'rxjs';
export interface CartLine { productId: number; productName: string; unitPrice: number; stockQuantity: number; quantity: number; lineTotal: number; }
export interface Cart { items: CartLine[]; total: number; }
@Injectable({ providedIn: 'root' })
export class CartService {
  private http = inject(HttpClient);
  private readonly url = 'http://localhost:5259/api/cart';
  private readonly state = new BehaviorSubject<Cart>({ items: [], total: 0 });
  readonly cart$ = this.state.asObservable();
  refresh(): Observable<Cart> { return this.http.get<Cart>(this.url).pipe(tap(cart => this.state.next(cart))); }
  add(productId: number, quantity = 1): Observable<Cart> { return this.http.post<Cart>(`${this.url}/items`, { productId, quantity }).pipe(tap(cart => this.state.next(cart))); }
  update(productId: number, quantity: number): Observable<Cart> { return this.http.put<Cart>(`${this.url}/items/${productId}`, { quantity }).pipe(tap(cart => this.state.next(cart))); }
  remove(productId: number): Observable<Cart> { return this.http.delete<Cart>(`${this.url}/items/${productId}`).pipe(tap(cart => this.state.next(cart))); }
}
