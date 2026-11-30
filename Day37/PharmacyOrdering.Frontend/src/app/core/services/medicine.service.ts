import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreateMedicineRequest,
  Medicine,
  MedicineSearchParams,
  PagedResult,
} from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class MedicineService {
  private http = inject(HttpClient);
  private url = `${environment.apiUrl}/medicines`;

  search(params: MedicineSearchParams = {}): Observable<PagedResult<Medicine>> {
    let httpParams = new HttpParams();
    Object.entries(params).forEach(([key, val]) => {
      if (val !== undefined && val !== null && val !== '') {
        httpParams = httpParams.set(key, String(val));
      }
    });
    return this.http.get<PagedResult<Medicine>>(this.url, { params: httpParams });
  }

  getById(id: number): Observable<Medicine> {
    return this.http.get<Medicine>(`${this.url}/${id}`);
  }

  create(request: CreateMedicineRequest): Observable<Medicine> {
    return this.http.post<Medicine>(this.url, request);
  }

  update(id: number, request: CreateMedicineRequest): Observable<Medicine> {
    return this.http.put<Medicine>(`${this.url}/${id}`, request);
  }

  deleteOrDeactivate(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }

  uploadImage(id: number, file: File): Observable<{ imageUrl: string }> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<{ imageUrl: string }>(`${this.url}/${id}/image`, formData);
  }
}
