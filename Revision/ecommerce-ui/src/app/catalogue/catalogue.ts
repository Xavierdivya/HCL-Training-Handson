import { CommonModule } from '@angular/common';
import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BehaviorSubject, combineLatest, debounceTime, shareReplay, startWith, switchMap } from 'rxjs';
import { CartService } from '../services/cart';
import { CatalogQuery, CatalogService } from '../services/catalog';
@Component({ selector: 'app-catalogue', standalone: true, imports: [CommonModule, ReactiveFormsModule, RouterLink], templateUrl: './catalogue.html', styleUrl: './catalogue.css' })
export class Catalogue {
  private catalog = inject(CatalogService); private cart = inject(CartService); private destroyRef = inject(DestroyRef);
  private page = new BehaviorSubject(1);
  readonly queryForm = new FormGroup({
    q: new FormControl('', { nonNullable: true }),
    categoryId: new FormControl<number | null>(null),
    minPrice: new FormControl<number | null>(null),
    maxPrice: new FormControl<number | null>(null),
    sort: new FormControl('name', { nonNullable: true })
  });
  readonly categories$ = this.catalog.categories().pipe(shareReplay({ bufferSize: 1, refCount: true }));
  readonly results$ = combineLatest([this.queryForm.valueChanges.pipe(debounceTime(180), startWith(this.queryForm.value)), this.page]).pipe(
    switchMap(([values, page]) => this.catalog.search({ q: values.q ?? '', categoryId: values.categoryId ?? null, minPrice: values.minPrice === null ? null : Number(values.minPrice), maxPrice: values.maxPrice === null ? null : Number(values.maxPrice), sort: values.sort ?? 'name', page, pageSize: 12 } satisfies CatalogQuery)),
    shareReplay({ bufferSize: 1, refCount: true })
  );
  readonly cart$ = this.cart.cart$; message = '';
  constructor() { this.cart.refresh().pipe(takeUntilDestroyed(this.destroyRef)).subscribe(); }
  add(productId: number): void { this.message = ''; this.cart.add(productId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: () => this.message = 'Added to your cart.', error: e => this.message = e?.error?.message ?? 'Could not add this item.' }); }
  changePage(page: number): void { if (page > 0) this.page.next(page); }
}
