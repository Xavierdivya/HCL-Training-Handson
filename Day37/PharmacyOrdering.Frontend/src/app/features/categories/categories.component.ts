import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Category } from '../../core/models/api.models';
import { CategoryService } from '../../core/services/category.service';

@Component({
  selector: 'app-categories',
  standalone: true,
  imports: [RouterLink],
  template: `
    <div class="container">
      <div class="page-head">
        <div>
          <h1>Medicine Categories</h1>
          <p>Browse pharmacy departments to find OTC and prescription products.</p>
        </div>
      </div>

      @if (loading()) {
        <div class="loading"><span class="spinner"></span> Loading categories...</div>
      } @else if (categories().length === 0) {
        <div class="empty">No categories available.</div>
      } @else {
        <div class="cat-grid">
          @for (cat of categories(); track cat.categoryId) {
            <div class="card cat-card">
              <div class="row between">
                <h3>{{ cat.name }}</h3>
                <span class="badge">{{ cat.medicineCount }} items</span>
              </div>
              <p class="muted">{{ cat.description }}</p>
              <a [routerLink]="['/medicines']" [queryParams]="{ categoryId: cat.categoryId }" class="btn btn-outline btn-sm">
                Browse Category →
              </a>
            </div>
          }
        </div>
      }
    </div>
  `,
  styles: [`
    .cat-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
      gap: 16px;
    }
    .cat-card { display: flex; flex-direction: column; justify-content: space-between; gap: 12px; }
  `],
})
export class CategoriesComponent implements OnInit {
  private categoryService = inject(CategoryService);
  categories = signal<Category[]>([]);
  loading = signal(true);

  ngOnInit(): void {
    this.categoryService.getAll().subscribe({
      next: (cats) => {
        this.categories.set(cats);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }
}
