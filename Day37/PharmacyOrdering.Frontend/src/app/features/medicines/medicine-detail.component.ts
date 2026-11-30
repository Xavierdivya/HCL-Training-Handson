import { Component, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Medicine } from '../../core/models/api.models';
import { AuthService } from '../../core/services/auth.service';
import { CartService } from '../../core/services/cart.service';
import { MedicineService } from '../../core/services/medicine.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-medicine-detail',
  standalone: true,
  imports: [CurrencyPipe, FormsModule, RouterLink],
  template: `
    <div class="container">
      <a routerLink="/medicines" class="back-link">← Back to Medicine Catalogue</a>

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading medicine details...</div>
      } @else if (!medicine()) {
        <div class="empty">Medicine not found.</div>
      } @else {
        @let med = medicine()!;
        <div class="card detail-grid">
          <div class="detail-media">
            @if (med.imageUrl) {
              <img [src]="med.imageUrl" [alt]="med.name" />
            } @else {
              <div class="placeholder">
                <svg viewBox="0 0 64 64" width="76" height="76">
                  <rect x="8" y="8" width="48" height="48" rx="14" fill="#e4f4ec"/>
                  <path d="M27 20h10v7h7v10h-7v7H27v-7h-7V27h7v-7z" fill="#0f7b4f"/>
                </svg>
              </div>
            }
          </div>

          <div class="detail-info">
            <div class="row">
              <span class="badge">{{ med.categoryName }}</span>
              @if (med.requiresSpecialAuthorization) {
                <span class="badge rx">Special Authorization Required</span>
              } @else if (med.isPrescriptionRequired) {
                <span class="badge rx">Prescription Required (Rx)</span>
              } @else {
                <span class="badge otc">Over The Counter (OTC)</span>
              }
            </div>

            <h1 style="margin-top: 10px;">{{ med.name }}</h1>
            <p class="muted">Generic Name: <strong>{{ med.genericName }}</strong> · Brand: <strong>{{ med.brandName }}</strong> · SKU: {{ med.sku }}</p>

            <div class="price-box">{{ med.price | currency:'USD':'symbol':'1.2-2' }}</div>

            <p class="desc">{{ med.description }}</p>

            @if (med.requiresSpecialAuthorization) {
              <div class="alert alert-warn">
                This medicine requires special regulatory authorization and is unavailable for self-service online ordering.
              </div>
            } @else if (med.isPrescriptionRequired) {
              <div class="alert alert-info">
                A valid prescription uploaded by you and approved by an authorized pharmacist is required prior to fulfillment.
              </div>
            }

            <div class="stock-line">
              @if (med.isInStock) {
                <span class="badge approved">Available Stock: {{ med.availableStock }} units</span>
              } @else {
                <span class="badge rejected">Currently Out of Stock</span>
              }
            </div>

            @if (!med.requiresSpecialAuthorization && med.isInStock && !auth.isAdmin() && !auth.isPharmacist()) {
              <div class="row" style="margin-top: 18px;">
                <input
                  type="number"
                  min="1"
                  [max]="med.availableStock"
                  [(ngModel)]="quantity"
                  style="width: 90px;"
                />
                <button type="button" class="btn" [disabled]="adding()" (click)="addToCart(med)">
                  {{ adding() ? 'Adding...' : 'Add to Cart' }}
                </button>
              </div>
            }
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .back-link { display: inline-block; margin-bottom: 16px; font-weight: 600; }
    .detail-grid {
      display: grid;
      grid-template-columns: 320px 1fr;
      gap: 28px;
      align-items: start;
    }
    .detail-media {
      height: 280px;
      border-radius: 12px;
      background: var(--brand-tint);
      display: flex;
      align-items: center;
      justify-content: center;
      overflow: hidden;
    }
    .detail-media img { width: 100%; height: 100%; object-fit: cover; }
    .price-box { font-size: 28px; font-weight: 700; color: var(--brand-dark); margin: 14px 0; }
    .desc { line-height: 1.65; margin-bottom: 16px; }
    @media (max-width: 760px) {
      .detail-grid { grid-template-columns: 1fr; }
    }
  `],
})
export class MedicineDetailComponent implements OnInit {
  auth = inject(AuthService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private medicineService = inject(MedicineService);
  private cartService = inject(CartService);
  private toast = inject(ToastService);

  medicine = signal<Medicine | null>(null);
  loading = signal(true);
  adding = signal(false);
  quantity = 1;

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!id) {
      this.loading.set(false);
      return;
    }

    this.medicineService.getById(id).subscribe({
      next: (m) => {
        this.medicine.set(m);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  addToCart(med: Medicine): void {
    if (!this.auth.isLoggedIn()) {
      this.toast.info('Please sign in as a customer to add items to your cart.');
      this.router.navigate(['/login'], { queryParams: { returnUrl: `/medicines/${med.medicineId}` } });
      return;
    }

    this.adding.set(true);
    this.cartService.addItem(med.medicineId, Math.max(1, this.quantity)).subscribe({
      next: () => {
        this.adding.set(false);
        this.toast.success(`Added ${this.quantity} × ${med.name} to cart.`);
      },
      error: (err) => {
        this.adding.set(false);
        this.toast.error(err.error?.message || 'Unable to add medicine to cart.');
      },
    });
  }
}
