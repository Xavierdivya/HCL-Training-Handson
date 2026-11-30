import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Prescription } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class PrescriptionService {
  private http = inject(HttpClient);
  private url = `${environment.apiUrl}/prescriptions`;

  upload(file: File, patientNotes?: string): Observable<Prescription> {
    const formData = new FormData();
    formData.append('file', file);
    if (patientNotes) {
      formData.append('patientNotes', patientNotes);
    }
    return this.http.post<Prescription>(this.url, formData);
  }

  getMyPrescriptions(): Observable<Prescription[]> {
    return this.http.get<Prescription[]>(`${this.url}/my`);
  }

  getById(id: number): Observable<Prescription> {
    return this.http.get<Prescription>(`${this.url}/${id}`);
  }

  downloadFile(id: number): Observable<Blob> {
    return this.http.get(`${this.url}/${id}/file`, { responseType: 'blob' });
  }
}
