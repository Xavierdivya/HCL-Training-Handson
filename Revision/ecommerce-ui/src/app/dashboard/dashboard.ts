import { ChangeDetectionStrategy, Component, computed, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { InventoryService } from '../services/inventory';

@Component({ selector: 'app-dashboard', standalone: true, imports: [CommonModule, RouterLink], templateUrl: './dashboard.html', styleUrl: './dashboard.css', changeDetection: ChangeDetectionStrategy.OnPush })
export class Dashboard implements OnInit {
  readonly store = inject(InventoryService);
  readonly highestCategoryRevenue = computed(() => Math.max(1, ...this.store.salesByCategory().map(item => item.revenue)));
  ngOnInit(): void { this.refresh(); }
  refresh(): void {
    this.store.loadDashboard().subscribe({ error: () => undefined });
    this.store.loadSalesByCategory().subscribe({ error: () => undefined });
  }
  setThreshold(event: Event): void {
    const value = Number((event.target as HTMLInputElement).value);
    this.store.setLowStockThreshold(value);
    this.refresh();
  }
}
