
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface Product {
  productId: number;
  productName: string;
  description: string | null;
  price: number;
  stockQuantity: number;
  isActive: boolean;
  categoryId: number;
  categoryName: string;
}

export interface ProductCreate {
  productName: string;
  description: string | null;
  price: number;
  stockQuantity: number;
  categoryId: number;
}

export interface ProductUpdate {
  productName: string;
  description: string | null;
  price: number;
  stockQuantity: number;
  categoryId: number;
  isActive: boolean;
}

@Injectable({
  providedIn: 'root'
})
export class ProductService {

  private http = inject(HttpClient);

  private apiUrl = 'http://localhost:5259/api/products';

  getProducts(): Observable<Product[]> {
    return this.http.get<Product[]>(this.apiUrl);
  }

  addProduct(product: ProductCreate): Observable<Product> {
    return this.http.post<Product>(this.apiUrl, product);
  }

  updateProduct(id: number, product: ProductUpdate): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/${id}`, product);
  }

  deleteProduct(id: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }
}
