import { CommonModule } from '@angular/common';
import { AbstractControl, FormArray, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { Component, DestroyRef, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Cart, CartService } from '../services/cart';
import { CheckoutRequest, OrdersService } from '../services/orders';

function combinedStreetLength(control: AbstractControl): ValidationErrors | null {
  const lines = control.get('streetLines') as FormArray | null;
  if (!lines) return null;
  const street = lines.controls.map(line => String(line.value).trim()).filter(Boolean).join(', ');
  return street.length > 150 ? { streetTooLong: true } : null;
}

@Component({
  selector: 'app-checkout', standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './checkout.html', styleUrl: './checkout.css'
})
export class Checkout {
  private fb = inject(FormBuilder);
  private cartService = inject(CartService);
  private orders = inject(OrdersService);
  private router = inject(Router);
  private destroyRef = inject(DestroyRef);
  readonly cart$ = this.cartService.cart$;
  cart: Cart | null = null;
  loading = false;
  error = '';

  readonly form = this.fb.group({
    address: this.fb.group({
      streetLines: this.fb.array([
        this.fb.control('', [Validators.required, Validators.maxLength(150)])
      ]),
      city: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(50)]],
      state: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(50)]],
      postalCode: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(10), Validators.pattern(/^[A-Za-z0-9 -]+$/)]]
    }, { validators: combinedStreetLength }),
    paymentMethod: ['Card' as CheckoutRequest['paymentMethod'], Validators.required]
  });

  get streetLines(): FormArray { return this.form.controls.address.controls.streetLines; }

  constructor() {
    this.cart$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(cart => this.cart = cart);
    this.cartService.refresh().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      error: () => this.error = 'Unable to load your cart. Please try again.'
    });
  }

  addStreetLine(): void {
    if (this.streetLines.length < 2) this.streetLines.push(this.fb.control('', Validators.maxLength(150)));
  }

  removeStreetLine(index: number): void {
    if (index > 0 && this.streetLines.length > 1) this.streetLines.removeAt(index);
  }

  submit(): void {
    this.error = '';
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (!this.cart?.items.length) {
      this.error = 'Your cart is empty.';
      return;
    }
    const value = this.form.getRawValue();
    const request: CheckoutRequest = {
      street: this.streetLines.getRawValue().map(line => line.trim()).filter(Boolean).join(', '),
      city: value.address.city!.trim(), state: value.address.state!.trim(),
      postalCode: value.address.postalCode!.trim(), paymentMethod: value.paymentMethod!
    };
    this.loading = true;
    this.orders.checkout(request).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: order => {
        this.loading = false;
        this.router.navigate(['/order-confirmation', order.orderId]);
      },
      error: response => {
        this.loading = false;
        this.error = response?.error?.message ??
          (response?.status === 402 ? 'Payment was declined. Your cart is unchanged.' : 'Checkout failed. Please review your cart and try again.');
      }
    });
  }
}
