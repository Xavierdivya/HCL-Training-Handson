
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface Category {
  categoryId: number;
  categoryName: string;
  description: string | null;
  isActive: boolean;
}

export interface CategoryCreate {
  categoryName: string;
  description: string | null;
}

export interface CategoryUpdate {
  categoryName: string;
  description: string | null;
  isActive: boolean;
}

@Injectable({
  providedIn: 'root'
})
export class CategoryService {

  private http = inject(HttpClient);

private apiUrl = 'http://localhost:5259/api/categories';
  getCategories(): Observable<Category[]> {
    return this.http.get<Category[]>(this.apiUrl);
  }

  addCategory(category: CategoryCreate): Observable<Category> {
    return this.http.post<Category>(this.apiUrl, category);
  }

  updateCategory(id: number, category: CategoryUpdate): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/${id}`, category);
  }

  deleteCategory(id: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }
}
