import { Component, EventEmitter, Input, Output } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Medicine } from '../../core/models/api.models';

@Component({
  selector: 'app-medicine-card',
  standalone: true,
  imports: [RouterLink, CurrencyPipe],
  template: `
    <article class="med-card">
      <div class="med-thumb">
        @if (medicine.imageUrl) {
          <img [src]="medicine.imageUrl" [alt]="medicine.name" />
        } @else {
          <div class="med-placeholder" aria-hidden="true">
            <svg viewBox="0 0 48 48" width="44" height="44">
              <rect x="6" y="6" width="36" height="36" rx="10" fill="#e4f4ec"/>
              <path d="M21 15h6v6h6v6h-6v6h-6v-6h-6v-6h6v-6z" fill="#0f7b4f"/>
            </svg>
          </div>
        }
        <div class="med-badges">
          @if (medicine.requiresSpecialAuthorization) {
            <span class="badge rx">Special Auth Only</span>
          } @else if (medicine.isPrescriptionRequired) {
            <span class="badge rx">Rx Required</span>
          } @else {
            <span class="badge otc">OTC</span>
          }
        </div>
      </div>

      <div class="med-body">
        <span class="cat-tag">{{ medicine.categoryName }}</span>
        <h3 class="med-title">
          <a [routerLink]="['/medicines', medicine.medicineId]">{{ medicine.name }}</a>
        </h3>
        <p class="med-meta">{{ medicine.genericName }}</p>
        <p class="med-brand">Brand: <strong>{{ medicine.brandName }}</strong></p>

        <div class="med-footer">
          <div>
            <div class="med-price">{{ medicine.price | currency:'USD':'symbol':'1.2-2' }}</div>
            @if (!medicine.isInStock) {
              <span class="stock-tag out">Out of stock</span>
            } @else if (medicine.isLowStock) {
              <span class="stock-tag low">Low stock ({{ medicine.availableStock }})</span>
            } @else {
              <span class="stock-tag ok">In stock ({{ medicine.availableStock }})</span>
            }
          </div>

          <div class="med-actions">
            <a [routerLink]="['/medicines', medicine.medicineId]" class="btn btn-outline btn-sm">Details</a>
            @if (!medicine.requiresSpecialAuthorization && medicine.isInStock && showAddToCart) {
              <button
                type="button"
                class="btn btn-sm"
                [disabled]="adding"
                (click)="addToCart.emit(medicine)"
              >
                {{ adding ? 'Adding...' : '+ Cart' }}
              </button>
            }
          </div>
        </div>
      </div>
    </article>
  `,
  styles: [`
    .med-card {
      background: #fff;
      border: 1px solid var(--line);
      border-radius: 14px;
      overflow: hidden;
      display: flex;
      flex-direction: column;
      box-shadow: var(--shadow);
      transition: transform 0.15s ease, box-shadow 0.15s ease;
    }
    .med-card:hover {
      transform: translateY(-2px);
      box-shadow: 0 10px 26px rgba(15, 123, 79, 0.1);
    }
    .med-thumb {
      position: relative;
      height: 150px;
      background: var(--brand-tint);
      display: flex;
      align-items: center;
      justify-content: center;
      overflow: hidden;
    }
    .med-thumb img {
      width: 100%;
      height: 100%;
      object-fit: cover;
    }
    .med-badges {
      position: absolute;
      top: 10px;
      right: 10px;
    }
    .med-body {
      padding: 16px;
      display: flex;
      flex-direction: column;
      flex: 1;
    }
    .cat-tag {
      font-size: 11px;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.04em;
      color: var(--brand);
      margin-bottom: 4px;
    }
    .med-title {
      font-size: 16px;
      margin: 0 0 4px;
    }
    .med-title a {
      color: var(--ink);
    }
    .med-meta {
      font-size: 13px;
      color: var(--muted);
      margin: 0 0 4px;
    }
    .med-brand {
      font-size: 13px;
      color: var(--muted);
      margin: 0 0 12px;
    }
    .med-footer {
      margin-top: auto;
      padding-top: 12px;
      border-top: 1px solid var(--line);
      display: flex;
      justify-content: space-between;
      align-items: flex-end;
      gap: 8px;
    }
    .med-price {
      font-size: 18px;
      font-weight: 700;
      color: var(--brand-dark);
    }
    .stock-tag {
      font-size: 12px;
      font-weight: 600;
    }
    .stock-tag.ok { color: var(--ok); }
    .stock-tag.low { color: var(--warn); }
    .stock-tag.out { color: var(--danger); }
    .med-actions {
      display: flex;
      gap: 6px;
    }
  `],
})
export class MedicineCardComponent {
  @Input({ required: true }) medicine!: Medicine;
  @Input() showAddToCart = true;
  @Input() adding = false;
  @Output() addToCart = new EventEmitter<Medicine>();
}
