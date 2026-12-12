import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Product } from './product';
import { Category } from './category';

export interface CatalogPage { items: Product[]; page: number; pageSize: number; totalCount: number; totalPages: number; }
export interface CatalogQuery { q: string; categoryId: number | null; minPrice: number | null; maxPrice: number | null; sort: string; page: number; pageSize: number; }

@Injectable({ providedIn: 'root' })
export class CatalogService {
  private http = inject(HttpClient);
  private readonly url = 'http://localhost:5259/api/catalog';
  search(query: CatalogQuery): Observable<CatalogPage> {
    let params = new HttpParams().set('sort', query.sort).set('page', query.page).set('pageSize', query.pageSize);
    if (query.q.trim()) params = params.set('q', query.q.trim());
    if (query.categoryId) params = params.set('categoryId', query.categoryId);
    if (query.minPrice !== null) params = params.set('minPrice', query.minPrice);
    if (query.maxPrice !== null) params = params.set('maxPrice', query.maxPrice);
    return this.http.get<CatalogPage>(`${this.url}/products`, { params });
  }
  categories(): Observable<Category[]> { return this.http.get<Category[]>(`${this.url}/categories`); }
}
