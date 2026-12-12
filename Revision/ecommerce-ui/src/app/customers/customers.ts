
import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { CustomerDetails } from '../customer-details/customer-details';

import {
  Customer,
  CustomerCreate,
  CustomerService,
  CustomerUpdate
} from '../services/customer';

@Component({
  selector: 'app-customers',
  standalone: true,
  imports: [CommonModule, FormsModule,CustomerDetails],
  templateUrl: './customers.html',
  styleUrl: './customers.css'
})
export class Customers implements OnInit {

  private customerService = inject(CustomerService);
  private cdr = inject(ChangeDetectorRef);

  customers: Customer[] = [];

  editingId: number | null = null;

  selectedCustomer: Customer | null = null;

  errorMessage = '';
  successMessage = '';

  customer: CustomerCreate = {
    firstName: '',
    lastName: '',
    email: '',
    password: '',
    phone: ''
  };

 ngOnInit(): void {
  console.log('Customers component initialized');
  this.loadCustomers();
}

  loadCustomers(): void {
  console.log('Fetching customers from API...');

  this.customerService.getCustomers().subscribe({
    next: (data) => {
      console.log('Customers received:', data);

      this.customers = data;
      this.errorMessage = '';
      this.cdr.markForCheck();
    },
    error: (error) => {
      console.error('Initial customer loading failed:', error);

      this.errorMessage = 'Unable to load customers. Check API connection.';
      this.cdr.markForCheck();
    }
  });
}

viewCustomer(customer: Customer): void {
  this.selectedCustomer = customer;
}
  saveCustomer(): void {
    this.errorMessage = '';
    this.successMessage = '';

    if (this.editingId === null) {

      this.customerService.addCustomer(this.customer).subscribe({
        next: () => {
          this.successMessage = 'Customer added successfully!';
          this.resetForm();
          this.loadCustomers();
        },
        error: (error) => {
          this.errorMessage =
            error.error?.message || 'Unable to add customer.';
        }
      });

    } else {

      const updateData: CustomerUpdate = {
        firstName: this.customer.firstName,
        lastName: this.customer.lastName,
        email: this.customer.email,
        phone: this.customer.phone
      };

      this.customerService.updateCustomer(
        this.editingId,
        updateData
      ).subscribe({
        next: () => {
          this.successMessage = 'Customer updated successfully!';
          this.resetForm();
          this.loadCustomers();
        },
        error: (error) => {
          this.errorMessage =
            error.error?.message || 'Unable to update customer.';
        }
      });
    }
  }

  editCustomer(customer: Customer): void {
    this.editingId = customer.customerId;

    this.customer = {
      firstName: customer.firstName,
      lastName: customer.lastName,
      email: customer.email,
      password: '',
      phone: customer.phone
    };

    this.successMessage = '';
    this.errorMessage = '';
  }

  deleteCustomer(id: number): void {
    if (!confirm('Are you sure you want to delete this customer?')) {
      return;
    }

    this.customerService.deleteCustomer(id).subscribe({
      next: () => {
        this.successMessage = 'Customer deleted successfully!';
        this.loadCustomers();

        if (this.editingId === id) {
          this.resetForm();
        }
      },
      error: (error) => {
        this.errorMessage =
          error.error?.message || 'Unable to delete customer.';
      }
    });
  }

  resetForm(): void {
    this.editingId = null;

    this.customer = {
      firstName: '',
      lastName: '',
      email: '',
      password: '',
      phone: ''
    };
  }
}