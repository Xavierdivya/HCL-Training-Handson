import { CommonModule } from '@angular/common';
import { Component, DestroyRef, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { switchMap } from 'rxjs';
import { OrderData, OrdersService } from '../services/orders';

@Component({ selector: 'app-order-confirmation', standalone: true, imports: [CommonModule, RouterLink], templateUrl: './order-confirmation.html', styleUrl: './order-confirmation.css' })
export class OrderConfirmation {
  private route = inject(ActivatedRoute); private service = inject(OrdersService); private destroyRef = inject(DestroyRef);
  order: OrderData | null = null; loading = true; error = '';
  constructor() {
    this.route.paramMap.pipe(switchMap(params => this.service.get(Number(params.get('id')))), takeUntilDestroyed(this.destroyRef)).subscribe({
      next: order => { this.order = order; this.loading = false; },
      error: response => { this.error = response?.error?.message ?? 'Your order was placed, but its confirmation could not be loaded.'; this.loading = false; }
    });
  }
}
