import { Component, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { DeliveryAddress, PaymentMethod, Prescription } from '../../core/models/api.models';
import { CartService } from '../../core/services/cart.service';
import { OrderService } from '../../core/services/order.service';
import { PrescriptionService } from '../../core/services/prescription.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-checkout',
  standalone: true,
  imports: [CurrencyPipe, FormsModule, ReactiveFormsModule, RouterLink],
  template: `
    <div class="container">
      <div class="page-head">
        <div>
          <h1>Checkout</h1>
          <p>Confirm delivery address, attach prescription if required, and choose payment method.</p>
        </div>
        <a routerLink="/cart" class="btn btn-outline btn-sm">Back to Cart</a>
      </div>

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading checkout...</div>
      } @else if (!cartService.cart() || cartService.cart()!.items.length === 0) {
        <div class="empty">
          <h3>Your cart is empty</h3>
          <a routerLink="/medicines" class="btn">Shop Medicines</a>
        </div>
      } @else {
        @let cart = cartService.cart()!;

        @if (error()) {
          <div class="alert alert-error">{{ error() }}</div>
        }

        <div class="checkout-grid">
          <div>
            <!-- 1. Delivery Address -->
            <div class="card">
              <div class="row between">
                <h2>1. Delivery Address</h2>
                <button type="button" class="btn btn-outline btn-sm" (click)="showNewAddress.set(!showNewAddress())">
                  {{ showNewAddress() ? 'Use Saved Address' : '+ Add New Address' }}
                </button>
              </div>

              @if (!showNewAddress() && addresses().length > 0) {
                <div class="addr-list">
                  @for (addr of addresses(); track addr.deliveryAddressId) {
                    <label class="addr-option" [class.selected]="selectedAddressId === addr.deliveryAddressId">
                      <input type="radio" name="addr" [value]="addr.deliveryAddressId" [(ngModel)]="selectedAddressId" />
                      <div>
                        <strong>{{ addr.recipientName }}</strong> · {{ addr.phoneNumber }}
                        <div class="muted" style="font-size: 13px;">
                          {{ addr.addressLine1 }}@if (addr.addressLine2) {, {{ addr.addressLine2 }}}, {{ addr.city }}, {{ addr.state }} {{ addr.postalCode }}, {{ addr.country }}
                        </div>
                      </div>
                    </label>
                  }
                </div>
              } @else {
                <form [formGroup]="addressForm" class="form-grid" style="margin-top: 12px;">
                  <div class="field">
                    <label>Recipient Name</label>
                    <input type="text" formControlName="recipientName" />
                  </div>
                  <div class="field">
                    <label>Phone Number</label>
                    <input type="tel" formControlName="phoneNumber" />
                  </div>
                  <div class="field full">
                    <label>Address Line 1</label>
                    <input type="text" formControlName="addressLine1" />
                  </div>
                  <div class="field full">
                    <label>Address Line 2 (Optional)</label>
                    <input type="text" formControlName="addressLine2" />
                  </div>
                  <div class="field">
                    <label>City</label>
                    <input type="text" formControlName="city" />
                  </div>
                  <div class="field">
                    <label>State / Province</label>
                    <input type="text" formControlName="state" />
                  </div>
                  <div class="field">
                    <label>Postal Code</label>
                    <input type="text" formControlName="postalCode" />
                  </div>
                  <div class="field">
                    <label>Country</label>
                    <input type="text" formControlName="country" />
                  </div>
                </form>
              }
            </div>

            <!-- 2. Prescription (if required) -->
            @if (cart.requiresPrescription) {
              <div class="card">
                <h2>2. Prescription Verification (Required)</h2>
                <p class="muted">Select an existing uploaded prescription or upload a new PDF/JPG/PNG prescription.</p>

                @if (prescriptions().length > 0) {
                  <div class="field">
                    <label>Select Prescription</label>
                    <select [(ngModel)]="selectedPrescriptionId">
                      <option [ngValue]="null">-- Choose a prescription --</option>
                      @for (rx of prescriptions(); track rx.prescriptionId) {
                        @if (rx.status !== 'Rejected') {
                          <option [ngValue]="rx.prescriptionId">
                            {{ rx.referenceNumber }} — {{ rx.originalFileName }} ({{ rx.status }})
                          </option>
                        }
                      }
                    </select>
                  </div>
                }

                <div class="upload-box">
                  <label><strong>Or Upload New Prescription</strong></label>
                  <input type="file" accept=".pdf,.jpg,.jpeg,.png" (change)="onFileSelected($event)" />
                  <input type="text" [(ngModel)]="rxNotes" placeholder="Optional clinic / reference note" style="margin-top: 8px;" />
                  <button
                    type="button"
                    class="btn btn-soft btn-sm"
                    style="margin-top: 8px;"
                    [disabled]="!pendingFile || uploadingRx()"
                    (click)="uploadPrescription()"
                  >
                    {{ uploadingRx() ? 'Uploading...' : 'Upload Prescription' }}
                  </button>
                </div>
              </div>
            }

            <!-- 3. Payment Method -->
            <div class="card">
              <h2>{{ cart.requiresPrescription ? '3.' : '2.' }} Payment Method</h2>
              <div class="addr-list">
                <label class="addr-option" [class.selected]="paymentMethod === 'CashOnDelivery'">
                  <input type="radio" name="pay" value="CashOnDelivery" [(ngModel)]="paymentMethod" />
                  <div>
                    <strong>Cash on Delivery</strong>
                    <div class="muted" style="font-size: 13px;">Pay upon delivery (status starts as Pending).</div>
                  </div>
                </label>

                <label class="addr-option" [class.selected]="paymentMethod === 'MockCardGateway'">
                  <input type="radio" name="pay" value="MockCardGateway" [(ngModel)]="paymentMethod" />
                  <div>
                    <strong>Online Payment (Development Mock Gateway)</strong>
                    <div class="muted" style="font-size: 13px;">Simulated development payment provider — no real card data is collected or stored.</div>
                  </div>
                </label>
              </div>

              @if (paymentMethod === 'MockCardGateway') {
                <label class="row" style="margin-top: 10px; font-size: 13px;">
                  <input type="checkbox" [(ngModel)]="simulatePaymentFailure" />
                  <span>Simulate payment failure (for testing error handling)</span>
                </label>
              }

              <div class="field" style="margin-top: 14px;">
                <label>Delivery / Order Notes (Optional)</label>
                <textarea [(ngModel)]="orderNotes" placeholder="Leave at reception, call on arrival, etc."></textarea>
              </div>
            </div>
          </div>

          <aside class="card summary-card">
            <h3>Order Summary</h3>
            @for (item of cart.items; track item.cartItemId) {
              <div class="sum-item">
                <span>{{ item.quantity }} × {{ item.medicineName }}</span>
                <span>{{ item.lineTotal | currency:'USD':'symbol':'1.2-2' }}</span>
              </div>
            }
            <div class="sum-total">
              <span>Total</span>
              <span>{{ cart.total | currency:'USD':'symbol':'1.2-2' }}</span>
            </div>

            <button
              type="button"
              class="btn btn-block"
              style="margin-top: 14px;"
              [disabled]="submitting()"
              (click)="placeOrder()"
            >
              {{ submitting() ? 'Placing Order...' : 'Place Order' }}
            </button>
          </aside>
        </div>
      }
    </div>
  `,
  styles: [`
    .checkout-grid {
      display: grid;
      grid-template-columns: 1fr 330px;
      gap: 20px;
      align-items: start;
    }
    .addr-list { display: flex; flex-direction: column; gap: 10px; margin-top: 12px; }
    .addr-option {
      display: flex;
      gap: 10px;
      align-items: flex-start;
      padding: 12px;
      border: 1px solid var(--line);
      border-radius: 10px;
      cursor: pointer;
    }
    .addr-option.selected { border-color: var(--brand); background: var(--brand-tint); }
    .upload-box {
      padding: 14px;
      border-radius: 10px;
      background: var(--brand-tint);
      margin-top: 10px;
    }
    .sum-item {
      display: flex;
      justify-content: space-between;
      gap: 8px;
      padding: 8px 0;
      border-bottom: 1px solid var(--line);
      font-size: 14px;
    }
    .sum-total {
      display: flex;
      justify-content: space-between;
      padding-top: 12px;
      font-size: 19px;
      font-weight: 700;
      color: var(--brand-dark);
    }
    @media (max-width: 880px) {
      .checkout-grid { grid-template-columns: 1fr; }
    }
  `],
})
export class CheckoutComponent implements OnInit {
  cartService = inject(CartService);
  private orderService = inject(OrderService);
  private prescriptionService = inject(PrescriptionService);
  private toast = inject(ToastService);
  private fb = inject(FormBuilder);
  private router = inject(Router);

  loading = signal(true);
  submitting = signal(false);
  uploadingRx = signal(false);
  showNewAddress = signal(false);
  error = signal('');

  addresses = signal<DeliveryAddress[]>([]);
  prescriptions = signal<Prescription[]>([]);

  selectedAddressId: number | null = null;
  selectedPrescriptionId: number | null = null;
  paymentMethod: PaymentMethod = 'CashOnDelivery';
  simulatePaymentFailure = false;
  orderNotes = '';
  pendingFile: File | null = null;
  rxNotes = '';

  addressForm = this.fb.nonNullable.group({
    recipientName: ['', Validators.required],
    phoneNumber: ['', Validators.required],
    addressLine1: ['', Validators.required],
    addressLine2: [''],
    city: ['', Validators.required],
    state: ['', Validators.required],
    postalCode: ['', Validators.required],
    country: ['USA', Validators.required],
    isDefault: [true],
  });

  ngOnInit(): void {
    this.cartService.loadCart().subscribe({
      next: () => this.loading.set(false),
      error: () => this.loading.set(false),
    });

    this.orderService.getAddresses().subscribe({
      next: (list) => {
        this.addresses.set(list);
        if (list.length === 0) {
          this.showNewAddress.set(true);
        } else {
          const def = list.find((a) => a.isDefault) || list[0];
          this.selectedAddressId = def.deliveryAddressId;
        }
      },
    });

    this.prescriptionService.getMyPrescriptions().subscribe({
      next: (list) => this.prescriptions.set(list),
    });
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.pendingFile = input.files?.[0] ?? null;
  }

  uploadPrescription(): void {
    if (!this.pendingFile) return;
    this.uploadingRx.set(true);
    this.prescriptionService.upload(this.pendingFile, this.rxNotes).subscribe({
      next: (rx) => {
        this.uploadingRx.set(false);
        this.prescriptions.update((list) => [rx, ...list]);
        this.selectedPrescriptionId = rx.prescriptionId;
        this.pendingFile = null;
        this.rxNotes = '';
        this.toast.success(`Prescription ${rx.referenceNumber} uploaded and selected.`);
      },
      error: (err) => {
        this.uploadingRx.set(false);
        this.toast.error(err.error?.message || 'Prescription upload failed.');
      },
    });
  }

  placeOrder(): void {
    const cart = this.cartService.cart();
    if (!cart || cart.items.length === 0) return;

    this.error.set('');
    if (cart.requiresPrescription && !this.selectedPrescriptionId) {
      this.error.set('Please select or upload a prescription before placing this order.');
      return;
    }

    let useNewAddress = this.showNewAddress() || this.addresses().length === 0;
    if (useNewAddress && this.addressForm.invalid) {
      this.error.set('Please complete all required delivery address fields.');
      return;
    }
    if (!useNewAddress && !this.selectedAddressId) {
      this.error.set('Please select a delivery address.');
      return;
    }

    this.submitting.set(true);
    this.orderService
      .placeOrder({
        deliveryAddressId: useNewAddress ? null : this.selectedAddressId,
        newDeliveryAddress: useNewAddress ? this.addressForm.getRawValue() : null,
        prescriptionId: cart.requiresPrescription ? this.selectedPrescriptionId : null,
        paymentMethod: this.paymentMethod,
        simulatePaymentFailure: this.simulatePaymentFailure,
        notes: this.orderNotes.trim() || undefined,
      })
      .subscribe({
        next: (order) => {
          this.submitting.set(false);
          this.cartService.resetLocal();
          this.toast.success(`Order ${order.orderNumber} placed!`);
          this.router.navigate(['/orders', order.orderId]);
        },
        error: (err) => {
          this.submitting.set(false);
          this.error.set(err.error?.message || 'Failed to place order.');
        },
      });
  }
}
