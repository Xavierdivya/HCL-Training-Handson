import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Cart } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class CartService {
  private http = inject(HttpClient);
  private url = `${environment.apiUrl}/cart`;

  private cartSignal = signal<Cart | null>(null);
  readonly cart = this.cartSignal.asReadonly();
  readonly itemCount = computed(() => this.cartSignal()?.totalItems ?? 0);

  loadCart(): Observable<Cart> {
    return this.http.get<Cart>(this.url).pipe(tap((c) => this.cartSignal.set(c)));
  }

  addItem(medicineId: number, quantity = 1): Observable<Cart> {
    return this.http
      .post<Cart>(`${this.url}/items`, { medicineId, quantity })
      .pipe(tap((c) => this.cartSignal.set(c)));
  }

  updateQuantity(cartItemId: number, quantity: number): Observable<Cart> {
    return this.http
      .put<Cart>(`${this.url}/items/${cartItemId}`, { quantity })
      .pipe(tap((c) => this.cartSignal.set(c)));
  }

  removeItem(cartItemId: number): Observable<Cart> {
    return this.http
      .delete<Cart>(`${this.url}/items/${cartItemId}`)
      .pipe(tap((c) => this.cartSignal.set(c)));
  }

  clearCart(): Observable<void> {
    return this.http.delete<void>(this.url).pipe(tap(() => this.cartSignal.set(null)));
  }

  resetLocal(): void {
    this.cartSignal.set(null);
  }
}
