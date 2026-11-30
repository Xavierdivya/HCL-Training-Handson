import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Category, Medicine } from '../../core/models/api.models';
import { AuthService } from '../../core/services/auth.service';
import { CartService } from '../../core/services/cart.service';
import { CategoryService } from '../../core/services/category.service';
import { MedicineService } from '../../core/services/medicine.service';
import { ToastService } from '../../core/services/toast.service';
import { MedicineCardComponent } from '../../shared/components/medicine-card.component';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [FormsModule, RouterLink, MedicineCardComponent],
  template: `
    <section class="hero">
      <div class="container hero-grid">
        <div>
          <span class="hero-pill">Verified Pharmacy &amp; Fast Fulfilment</span>
          <h1>Trusted Medicines, Verified Prescriptions &amp; Healthcare Essentials</h1>
          <p class="hero-sub">
            Browse over-the-counter products, upload prescriptions securely for licensed pharmacist review, and track your orders with real-time stock checks.
          </p>

          <form class="hero-search" (ngSubmit)="searchCatalog()">
            <input
              type="text"
              [(ngModel)]="searchTerm"
              name="searchTerm"
              placeholder="Search medicines by name, generic name, or brand..."
            />
            <button type="submit" class="btn">Search</button>
          </form>

          <div class="hero-actions">
            <a routerLink="/medicines" class="btn btn-soft">Browse All Medicines</a>
            @if (auth.isCustomer()) {
              <a routerLink="/prescriptions" class="btn btn-outline">Upload Prescription</a>
            } @else if (!auth.isLoggedIn()) {
              <a routerLink="/register" class="btn btn-outline">Create Customer Account</a>
            }
          </div>
        </div>

        <div class="hero-panel">
          <h3>Seasonal Offers &amp; Pharmacy Care</h3>
          <div class="promo-card">
            <span class="badge otc">Promo</span>
            <h4>Up to 15% Off Wellness &amp; Daily Vitamins</h4>
            <p class="muted">Verified non-expired stock shipped directly from licensed batches.</p>
            <a routerLink="/medicines" [queryParams]="{ popularOnly: true }">Shop Popular Items →</a>
          </div>
          <div class="promo-card">
            <span class="badge rx">Pharmacist Care</span>
            <h4>Prescription Verification Included</h4>
            <p class="muted">Every Rx order is reviewed by an authorized pharmacist prior to dispatch.</p>
            <a routerLink="/prescriptions">Manage Prescriptions →</a>
          </div>
        </div>
      </div>
    </section>

    <div class="container">
      <section class="section">
        <div class="page-head">
          <div>
            <h2>Shop by Category</h2>
            <p>Explore essential healthcare categories.</p>
          </div>
          <a routerLink="/categories" class="btn btn-outline btn-sm">All Categories</a>
        </div>

        <div class="cat-grid">
          @for (cat of categories(); track cat.categoryId) {
            <a [routerLink]="['/medicines']" [queryParams]="{ categoryId: cat.categoryId }" class="cat-card">
              <div class="cat-name">{{ cat.name }}</div>
              <div class="cat-count muted">{{ cat.medicineCount }} products</div>
            </a>
          }
        </div>
      </section>

      <section class="section">
        <div class="page-head">
          <div>
            <h2>Featured Medicines</h2>
            <p>Highlighted OTC and prescription essentials.</p>
          </div>
          <a routerLink="/medicines" [queryParams]="{ featuredOnly: true }" class="btn btn-outline btn-sm">View Catalogue</a>
        </div>

        @if (loading()) {
          <div class="loading"><span class="spinner"></span> Loading featured medicines...</div>
        } @else if (featured().length === 0) {
          <div class="empty">No featured medicines right now.</div>
        } @else {
          <div class="med-grid">
            @for (med of featured(); track med.medicineId) {
              <app-medicine-card
                [medicine]="med"
                [showAddToCart]="!auth.isAdmin() && !auth.isPharmacist()"
                [adding]="addingId() === med.medicineId"
                (addToCart)="onAddToCart($event)"
              />
            }
          </div>
        }
      </section>

      <section class="section">
        <div class="page-head">
          <div>
            <h2>Popular Products</h2>
            <p>Frequently ordered healthcare &amp; wellness items.</p>
          </div>
          <a routerLink="/medicines" class="btn btn-outline btn-sm">See All</a>
        </div>

        @if (!loading() && popular().length > 0) {
          <div class="med-grid">
            @for (med of popular(); track med.medicineId) {
              <app-medicine-card
                [medicine]="med"
                [showAddToCart]="!auth.isAdmin() && !auth.isPharmacist()"
                [adding]="addingId() === med.medicineId"
                (addToCart)="onAddToCart($event)"
              />
            }
          </div>
        }
      </section>
    </div>
  `,
  styles: [`
    .hero {
      background: linear-gradient(135deg, #e7f6ee 0%, #f6fbf8 60%, #ffffff 100%);
      border-bottom: 1px solid var(--line);
      padding: 40px 0;
      margin-top: -28px;
      margin-bottom: 32px;
    }
    .hero-grid {
      display: grid;
      grid-template-columns: 1.35fr 0.9fr;
      gap: 28px;
      align-items: center;
    }
    .hero-pill {
      display: inline-block;
      background: var(--brand-soft);
      color: var(--brand-dark);
      font-weight: 700;
      font-size: 12px;
      padding: 4px 12px;
      border-radius: 99px;
      margin-bottom: 12px;
    }
    .hero h1 { font-size: 34px; margin-bottom: 12px; }
    .hero-sub { color: var(--muted); font-size: 16px; margin-bottom: 20px; }
    .hero-search {
      display: flex;
      gap: 8px;
      margin-bottom: 16px;
    }
    .hero-search input { flex: 1; }
    .hero-actions { display: flex; gap: 10px; flex-wrap: wrap; }
    .hero-panel {
      background: #fff;
      border: 1px solid var(--line);
      border-radius: 14px;
      padding: 18px;
      box-shadow: var(--shadow);
    }
    .promo-card {
      padding: 12px;
      border-radius: 10px;
      background: var(--brand-tint);
      margin-top: 12px;
    }
    .promo-card h4 { margin: 6px 0 4px; font-size: 15px; }
    .promo-card a { font-size: 13px; font-weight: 600; }
    .section { margin-bottom: 40px; }
    .cat-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(175px, 1fr));
      gap: 12px;
    }
    .cat-card {
      background: #fff;
      border: 1px solid var(--line);
      border-radius: 12px;
      padding: 16px;
      text-decoration: none;
      transition: border-color 0.15s ease, transform 0.12s ease;
    }
    .cat-card:hover { border-color: var(--brand); transform: translateY(-2px); text-decoration: none; }
    .cat-name { font-weight: 700; color: var(--ink); margin-bottom: 4px; }
    .cat-count { font-size: 12px; }
    .med-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(250px, 1fr));
      gap: 18px;
    }
    @media (max-width: 860px) {
      .hero-grid { grid-template-columns: 1fr; }
      .hero h1 { font-size: 26px; }
    }
  `],
})
export class HomeComponent implements OnInit {
  auth = inject(AuthService);
  private categoryService = inject(CategoryService);
  private medicineService = inject(MedicineService);
  private cartService = inject(CartService);
  private toast = inject(ToastService);
  private router = inject(Router);

  searchTerm = '';
  categories = signal<Category[]>([]);
  featured = signal<Medicine[]>([]);
  popular = signal<Medicine[]>([]);
  loading = signal(true);
  addingId = signal<number | null>(null);

  ngOnInit(): void {
    this.categoryService.getAll().subscribe({
      next: (cats) => this.categories.set(cats),
    });

    this.medicineService.search({ featuredOnly: true, pageSize: 4 }).subscribe({
      next: (res) => {
        this.featured.set(res.items);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });

    this.medicineService.search({ popularOnly: true, pageSize: 4 }).subscribe({
      next: (res) => this.popular.set(res.items),
    });
  }

  searchCatalog(): void {
    this.router.navigate(['/medicines'], {
      queryParams: this.searchTerm.trim() ? { search: this.searchTerm.trim() } : {},
    });
  }

  onAddToCart(med: Medicine): void {
    if (!this.auth.isLoggedIn()) {
      this.toast.info('Please sign in as a customer to add medicines to your cart.');
      this.router.navigate(['/login'], { queryParams: { returnUrl: '/medicines' } });
      return;
    }
    this.addingId.set(med.medicineId);
    this.cartService.addItem(med.medicineId, 1).subscribe({
      next: () => {
        this.addingId.set(null);
        this.toast.success(`Added ${med.name} to cart.`);
      },
      error: (err) => {
        this.addingId.set(null);
        this.toast.error(err.error?.message || 'Could not add medicine to cart.');
      },
    });
  }
}
