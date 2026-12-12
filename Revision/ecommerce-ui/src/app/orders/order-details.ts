import { CommonModule } from '@angular/common';
import { Component, DestroyRef, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { OrdersService, OrderData } from '../services/orders';
import { switchMap } from 'rxjs';

@Component({ selector: 'app-order-details', standalone: true, imports: [CommonModule, RouterLink], templateUrl: './order-details.html', styleUrl: './order-details.css' })
export class OrderDetails {
  private route = inject(ActivatedRoute); private service = inject(OrdersService); private destroyRef = inject(DestroyRef);
  order: OrderData | null = null; loading = true; error = '';
  constructor() {
    this.route.paramMap.pipe(switchMap(params => this.service.get(Number(params.get('id')))), takeUntilDestroyed(this.destroyRef)).subscribe({
      next: order => { this.order = order; this.loading = false; },
      error: response => { this.error = response?.error?.message ?? 'Unable to load this order.'; this.loading = false; }
    });
  }
}
