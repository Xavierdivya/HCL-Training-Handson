import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';

import { HomeComponent } from './features/home/home.component';
import { CategoriesComponent } from './features/categories/categories.component';
import { MedicineListComponent } from './features/medicines/medicine-list.component';
import { MedicineDetailComponent } from './features/medicines/medicine-detail.component';
import { LoginComponent } from './features/auth/login.component';
import { RegisterComponent } from './features/auth/register.component';
import { CartComponent } from './features/cart/cart.component';
import { CheckoutComponent } from './features/checkout/checkout.component';
import { PrescriptionsComponent } from './features/prescriptions/prescriptions.component';
import { OrdersComponent } from './features/customer/orders.component';
import { OrderDetailComponent } from './features/customer/order-detail.component';
import { PharmacistDashboardComponent } from './features/pharmacist/pharmacist-dashboard.component';
import { PrescriptionReviewComponent } from './features/pharmacist/prescription-review.component';
import { AdminDashboardComponent } from './features/admin/admin-dashboard.component';
import { AdminCategoriesComponent } from './features/admin/admin-categories.component';
import { AdminMedicinesComponent } from './features/admin/admin-medicines.component';
import { AdminInventoryComponent } from './features/admin/admin-inventory.component';
import { AdminOrdersComponent } from './features/admin/admin-orders.component';
import { AdminUsersComponent } from './features/admin/admin-users.component';

export const routes: Routes = [
  // Public
  { path: '', component: HomeComponent },
  { path: 'categories', component: CategoriesComponent },
  { path: 'medicines', component: MedicineListComponent },
  { path: 'medicines/:id', component: MedicineDetailComponent },
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },

  // Customer
  {
    path: 'cart',
    component: CartComponent,
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Customer'] },
  },
  {
    path: 'checkout',
    component: CheckoutComponent,
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Customer'] },
  },
  {
    path: 'prescriptions',
    component: PrescriptionsComponent,
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Customer'] },
  },
  {
    path: 'orders',
    component: OrdersComponent,
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Customer'] },
  },
  {
    path: 'orders/:id',
    component: OrderDetailComponent,
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Customer'] },
  },

  // Pharmacist
  {
    path: 'pharmacist',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Pharmacist'] },
    children: [
      { path: '', component: PharmacistDashboardComponent },
      { path: 'prescriptions', component: PrescriptionReviewComponent },
    ],
  },

  // Admin
  {
    path: 'admin',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Admin'] },
    children: [
      { path: '', component: AdminDashboardComponent },
      { path: 'categories', component: AdminCategoriesComponent },
      { path: 'medicines', component: AdminMedicinesComponent },
      { path: 'inventory', component: AdminInventoryComponent },
      { path: 'orders', component: AdminOrdersComponent },
      { path: 'users', component: AdminUsersComponent },
    ],
  },

  { path: '**', redirectTo: '' },
];
