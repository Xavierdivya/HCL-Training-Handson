import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AddBatchRequest,
  AdminDashboardStats,
  CreatePharmacistRequest,
  InventoryAlerts,
  InventoryTransaction,
  MedicineBatch,
  Order,
  OrderStatus,
  PharmacistDashboardStats,
  Prescription,
  PrescriptionStatus,
  ReviewPrescriptionRequest,
  Role,
  UpdateBatchStockRequest,
  UserSummary,
} from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class AdminService {
  private http = inject(HttpClient);
  private adminUrl = `${environment.apiUrl}/admin`;
  private inventoryUrl = `${environment.apiUrl}/inventory`;
  private usersUrl = `${environment.apiUrl}/users`;
  private pharmacistUrl = `${environment.apiUrl}/pharmacist`;

  // Admin dashboard & orders
  getAdminDashboard(): Observable<AdminDashboardStats> {
    return this.http.get<AdminDashboardStats>(`${this.adminUrl}/dashboard`);
  }

  getAllOrders(status?: OrderStatus): Observable<Order[]> {
    let params = new HttpParams();
    if (status) params = params.set('status', status);
    return this.http.get<Order[]>(`${this.adminUrl}/orders`, { params });
  }

  updateOrderStatus(orderId: number, status: OrderStatus): Observable<Order> {
    return this.http.put<Order>(`${this.adminUrl}/orders/${orderId}/status`, { status });
  }

  // Inventory
  getBatches(medicineId?: number): Observable<MedicineBatch[]> {
    let params = new HttpParams();
    if (medicineId) params = params.set('medicineId', String(medicineId));
    return this.http.get<MedicineBatch[]>(`${this.inventoryUrl}/batches`, { params });
  }

  addBatch(request: AddBatchRequest): Observable<MedicineBatch> {
    return this.http.post<MedicineBatch>(`${this.inventoryUrl}/batches`, request);
  }

  updateBatch(batchId: number, request: UpdateBatchStockRequest): Observable<MedicineBatch> {
    return this.http.put<MedicineBatch>(`${this.inventoryUrl}/batches/${batchId}`, request);
  }

  getInventoryAlerts(): Observable<InventoryAlerts> {
    return this.http.get<InventoryAlerts>(`${this.inventoryUrl}/alerts`);
  }

  getInventoryTransactions(medicineId?: number): Observable<InventoryTransaction[]> {
    let params = new HttpParams();
    if (medicineId) params = params.set('medicineId', String(medicineId));
    return this.http.get<InventoryTransaction[]>(`${this.inventoryUrl}/transactions`, { params });
  }

  // Users
  getUsers(role?: Role): Observable<UserSummary[]> {
    let params = new HttpParams();
    if (role) params = params.set('role', role);
    return this.http.get<UserSummary[]>(this.usersUrl, { params });
  }

  createPharmacist(request: CreatePharmacistRequest): Observable<UserSummary> {
    return this.http.post<UserSummary>(`${this.usersUrl}/pharmacists`, request);
  }

  updateUserStatus(userId: string, isActive: boolean): Observable<UserSummary> {
    return this.http.put<UserSummary>(`${this.usersUrl}/${userId}/status`, { isActive });
  }

  assignUserRole(userId: string, role: Role): Observable<UserSummary> {
    return this.http.put<UserSummary>(`${this.usersUrl}/${userId}/role`, { role });
  }

  // Pharmacist endpoints
  getPharmacistDashboard(): Observable<PharmacistDashboardStats> {
    return this.http.get<PharmacistDashboardStats>(`${this.pharmacistUrl}/dashboard`);
  }

  getPharmacistPrescriptions(status?: PrescriptionStatus): Observable<Prescription[]> {
    let params = new HttpParams();
    if (status) params = params.set('status', status);
    return this.http.get<Prescription[]>(`${this.pharmacistUrl}/prescriptions`, { params });
  }

  reviewPrescription(prescriptionId: number, request: ReviewPrescriptionRequest): Observable<Prescription> {
    return this.http.put<Prescription>(`${this.pharmacistUrl}/prescriptions/${prescriptionId}/review`, request);
  }

  getOrdersAwaitingReview(): Observable<Order[]> {
    return this.http.get<Order[]>(`${this.pharmacistUrl}/orders/awaiting-review`);
  }

  pharmacistUpdateOrderStatus(orderId: number, status: OrderStatus): Observable<Order> {
    return this.http.put<Order>(`${this.pharmacistUrl}/orders/${orderId}/status`, { status });
  }
}
