
import { Routes } from '@angular/router';
import { Customers } from './customers/customers';
import { Categories } from './categories/categories';
import { Products } from './products/products';
import { Register } from './auth/register/register';
import { Login } from './auth/login/login';
import { Catalogue } from './catalogue/catalogue';
import { ShoppingCart } from './cart/cart';
import { authGuard } from './services/auth.guard';
import { roleGuard } from './services/role.guard';

export const routes: Routes = [
  {
    path: '',
    redirectTo: 'catalogue',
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
    path: 'catalogue',
    component: Catalogue,
    canActivate: [authGuard, roleGuard(['Customer', 'Admin'])]
  },
  {
    path: 'cart',
    component: ShoppingCart,
    canActivate: [authGuard, roleGuard(['Customer'])]
  },
  {
    path: 'customers',
    component: Customers,
    canActivate: [authGuard, roleGuard(['Admin'])]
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
