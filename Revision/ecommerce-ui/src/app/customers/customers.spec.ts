import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { Customers } from './customers';
import { CustomerService } from '../services/customer';

describe('Customers', () => {
  let component: Customers;
  let fixture: ComponentFixture<Customers>;

  const mockCustomers = [
    {
      customerId: 1,
      firstName: 'Divya',
      lastName: 'Xavier',
      email: 'divya@example.com',
      phone: '9876543210',
      createdAt: '2026-12-07T10:00:00'
    }
  ];

  const customerServiceMock = {
    getCustomers: vi.fn(),
    addCustomer: vi.fn(),
    updateCustomer: vi.fn(),
    deleteCustomer: vi.fn()
  };

  beforeEach(async () => {
    customerServiceMock.getCustomers.mockReturnValue(of(mockCustomers));

    await TestBed.configureTestingModule({
      imports: [Customers],
      providers: [
        { provide: CustomerService, useValue: customerServiceMock }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(Customers);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should load customers on init', () => {
    expect(component.customers.length).toBe(1);
    expect(component.customers[0].email).toBe('divya@example.com');
  });

  it('should handle customer loading errors', () => {
    customerServiceMock.getCustomers.mockReturnValue(
      throwError(() => new Error('API error'))
    );

    component.loadCustomers();

    expect(component.errorMessage).toBe(
      'Unable to load customers. Check API connection.'
    );
  });
});
