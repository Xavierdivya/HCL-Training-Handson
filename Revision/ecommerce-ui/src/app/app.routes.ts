
import { Routes } from '@angular/router';
import { Customers } from './customers/customers';
import { Categories } from './categories/categories';
import { Products } from './products/products';

export const routes: Routes = [
  {
    path: '',
    redirectTo: 'customers',
    pathMatch: 'full'
  },
  {
    path: 'customers',
    component: Customers
  },
  {
    path: 'categories',
    component: Categories
  },
  {
    path: 'products',
    component: Products
  }
];