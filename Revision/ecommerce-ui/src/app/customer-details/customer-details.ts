
import { Component, Input, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Customer } from '../services/customer';

@Component({
  selector: 'app-customer-details',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './customer-details.html'
})
export class CustomerDetails {
  @Input() customer: Customer | null = null;

  @Output() close = new EventEmitter<void>();
}