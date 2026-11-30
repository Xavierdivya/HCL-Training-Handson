import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Category, Medicine } from '../../core/models/api.models';
import { AuthService } from '../../core/services/auth.service';
import { CartService } from '../../core/services/cart.service';
import { CategoryService } from '../../core/services/category.service';
import { MedicineService } from '../../core/services/medicine.service';
import { ToastService } from '../../core/services/toast.service';
import { MedicineCardComponent } from '../../shared/components/medicine-card.component';

@Component({
  selector: 'app-medicine-list',
  standalone: true,
  imports: [FormsModule, MedicineCardComponent],
  template: `
    <div class="container">
      <div class="page-head">
        <div>
          <h1>Medicine Catalogue</h1>
          <p>Search by name or brand, filter by category and price, and check live stock availability.</p>
        </div>
      </div>

      <form class="card filter-bar" (ngSubmit)="applyFilters(1)">
        <div class="form-grid">
          <div class="field">
            <label for="search">Search Medicine / Generic</label>
            <input id="search" type="text" [(ngModel)]="search" name="search" placeholder="e.g. Paracetamol, Amoxicillin" />
          </div>

          <div class="field">
            <label for="brand">Brand Name</label>
            <input id="brand" type="text" [(ngModel)]="brand" name="brand" placeholder="e.g. CareTrack, MediRelief" />
          </div>

          <div class="field">
            <label for="category">Category</label>
            <select id="category" [(ngModel)]="categoryId" name="categoryId">
              <option [ngValue]="null">All Categories</option>
              @for (c of categories(); track c.categoryId) {
                <option [ngValue]="c.categoryId">{{ c.name }}</option>
              }
            </select>
          </div>

          <div class="field">
            <label for="rxFilter">Type</label>
            <select id="rxFilter" [(ngModel)]="prescriptionRequired" name="prescriptionRequired">
              <option [ngValue]="null">All (OTC &amp; Rx)</option>
              <option [ngValue]="false">Over the Counter (OTC)</option>
              <option [ngValue]="true">Prescription Required (Rx)</option>
            </select>
          </div>

          <div class="field">
            <label for="minPrice">Min Price ($)</label>
            <input id="minPrice" type="number" min="0" step="0.5" [(ngModel)]="minPrice" name="minPrice" />
          </div>

          <div class="field">
            <label for="maxPrice">Max Price ($)</label>
            <input id="maxPrice" type="number" min="0" step="0.5" [(ngModel)]="maxPrice" name="maxPrice" />
          </div>

          <div class="field">
            <label for="sortBy">Sort By</label>
            <select id="sortBy" [(ngModel)]="sortBy" name="sortBy">
              <option value="name_asc">Name (A–Z)</option>
              <option value="name_desc">Name (Z–A)</option>
              <option value="price_asc">Price: Low to High</option>
              <option value="price_desc">Price: High to Low</option>
              <option value="newest">Newest</option>
            </select>
          </div>
        </div>

        <div class="row">
          <button type="submit" class="btn btn-sm">Apply Filters</button>
          <button type="button" class="btn btn-outline btn-sm" (click)="resetFilters()">Reset</button>
        </div>
      </form>

      <div class="spacer"></div>

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading medicines...</div>
      } @else if (medicines().length === 0) {
        <div class="empty">No medicines matched your search criteria.</div>
      } @else {
        <div class="row between muted" style="margin-bottom: 12px; font-size: 13px;">
          <span>Showing {{ medicines().length }} of {{ totalCount() }} medicines</span>
          <span>Page {{ page() }} of {{ totalPages() }}</span>
        </div>

        <div class="med-grid">
          @for (med of medicines(); track med.medicineId) {
            <app-medicine-card
              [medicine]="med"
              [showAddToCart]="!auth.isAdmin() && !auth.isPharmacist()"
              [adding]="addingId() === med.medicineId"
              (addToCart)="onAddToCart($event)"
            />
          }
        </div>

        @if (totalPages() > 1) {
          <div class="pagination">
            <button type="button" class="btn btn-outline btn-sm" [disabled]="page() <= 1" (click)="applyFilters(page() - 1)">
              ← Previous
            </button>
            <span>Page {{ page() }} of {{ totalPages() }}</span>
            <button type="button" class="btn btn-outline btn-sm" [disabled]="page() >= totalPages()" (click)="applyFilters(page() + 1)">
              Next →
            </button>
          </div>
        }
      }
    </div>
  `,
  styles: [`
    .filter-bar { padding: 18px; }
    .med-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(255px, 1fr));
      gap: 18px;
    }
    .pagination {
      display: flex;
      justify-content: center;
      align-items: center;
      gap: 14px;
      margin-top: 28px;
    }
  `],
})
export class MedicineListComponent implements OnInit {
  auth = inject(AuthService);
  private medicineService = inject(MedicineService);
  private categoryService = inject(CategoryService);
  private cartService = inject(CartService);
  private toast = inject(ToastService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);

  categories = signal<Category[]>([]);
  medicines = signal<Medicine[]>([]);
  loading = signal(true);
  addingId = signal<number | null>(null);

  search = '';
  brand = '';
  categoryId: number | null = null;
  minPrice: number | null = null;
  maxPrice: number | null = null;
  prescriptionRequired: boolean | null = null;
  sortBy = 'name_asc';
  featuredOnly = false;
  popularOnly = false;

  page = signal(1);
  totalPages = signal(1);
  totalCount = signal(0);

  ngOnInit(): void {
    this.categoryService.getAll().subscribe({
      next: (cats) => this.categories.set(cats),
    });

    this.route.queryParamMap.subscribe((params) => {
      this.search = params.get('search') || '';
      const cat = params.get('categoryId');
      this.categoryId = cat ? Number(cat) : null;
      this.featuredOnly = params.get('featuredOnly') === 'true';
      this.popularOnly = params.get('popularOnly') === 'true';
      this.loadMedicines(1);
    });
  }

  applyFilters(targetPage: number): void {
    this.featuredOnly = false;
    this.popularOnly = false;
    this.loadMedicines(targetPage);
  }

  resetFilters(): void {
    this.search = '';
    this.brand = '';
    this.categoryId = null;
    this.minPrice = null;
    this.maxPrice = null;
    this.prescriptionRequired = null;
    this.sortBy = 'name_asc';
    this.featuredOnly = false;
    this.popularOnly = false;
    this.loadMedicines(1);
  }

  private loadMedicines(targetPage: number): void {
    this.loading.set(true);
    this.medicineService
      .search({
        search: this.search.trim() || undefined,
        brand: this.brand.trim() || undefined,
        categoryId: this.categoryId,
        minPrice: this.minPrice,
        maxPrice: this.maxPrice,
        prescriptionRequired: this.prescriptionRequired,
        featuredOnly: this.featuredOnly || undefined,
        popularOnly: this.popularOnly || undefined,
        sortBy: this.sortBy,
        page: targetPage,
        pageSize: 8,
      })
      .subscribe({
        next: (res) => {
          this.medicines.set(res.items);
          this.page.set(res.page);
          this.totalPages.set(Math.max(1, res.totalPages));
          this.totalCount.set(res.totalCount);
          this.loading.set(false);
        },
        error: () => this.loading.set(false),
      });
  }

  onAddToCart(med: Medicine): void {
    if (!this.auth.isLoggedIn()) {
      this.toast.info('Please sign in as a customer to add items to your cart.');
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
        this.toast.error(err.error?.message || 'Unable to add item to cart.');
      },
    });
  }
}
