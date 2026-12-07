
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CustomerDetails } from './customer-details';

describe('CustomerDetails', () => {
  let component: CustomerDetails;
  let fixture: ComponentFixture<CustomerDetails>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CustomerDetails]
    }).compileComponents();

    fixture = TestBed.createComponent(CustomerDetails);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should accept a customer input', () => {
    const customer = {
      customerId: 1,
      firstName: 'Divya',
      lastName: 'X',
      email: 'divya@example.com'
    };

    fixture.componentRef.setInput('customer', customer);
    fixture.detectChanges();

    expect(component.customer).toEqual(customer);
  });

  it('should emit close event', () => {
    let emitted = false;

    component.close.subscribe(() => {
      emitted = true;
    });

    component.close.emit();

    expect(emitted).toBe(true);
  });
});
