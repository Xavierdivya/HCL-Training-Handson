
import { Routes } from '@angular/router';
import { Customers } from './customers/customers';
import { Categories } from './categories/categories';
import { Products } from './products/products';
import { Register } from './auth/register/register';
import { Login } from './auth/login/login';
import { authGuard } from './services/auth.guard';
import { roleGuard } from './services/role.guard';

export const routes: Routes = [
  {
    path: '',
    redirectTo: 'customers',
    pathMatch: 'full'
  },
  {
    path: 'register',
    component: Register
  },
  {
    path: 'login',
    component: Login
  },
  {
    path: 'customers',
    component: Customers,
    canActivate: [authGuard]
  },
  {
    path: 'categories',
    component: Categories,
    canActivate: [authGuard, roleGuard(['Admin'])]
  },
  {
    path: 'products',
    component: Products,
    canActivate: [authGuard, roleGuard(['Admin'])]
  },
  {
    path: '**',
    redirectTo: 'login'
  }
];