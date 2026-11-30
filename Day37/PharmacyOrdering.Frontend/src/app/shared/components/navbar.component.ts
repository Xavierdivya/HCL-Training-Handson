import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { CartService } from '../../core/services/cart.service';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive],
  template: `
    <header class="nav-header">
      <div class="container nav-inner">
        <a routerLink="/" class="brand" (click)="menuOpen.set(false)">
          <span class="brand-icon" aria-hidden="true">+</span>
          <span>MedCare <strong>Pharmacy</strong></span>
        </a>

        <button type="button" class="nav-toggle" (click)="menuOpen.set(!menuOpen())" aria-label="Toggle navigation">
          ☰
        </button>

        <nav class="nav-links" [class.open]="menuOpen()">
          @if (!auth.isAdmin() && !auth.isPharmacist()) {
            <a routerLink="/" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }" (click)="menuOpen.set(false)">Home</a>
            <a routerLink="/medicines" routerLinkActive="active" (click)="menuOpen.set(false)">Medicines</a>
            <a routerLink="/categories" routerLinkActive="active" (click)="menuOpen.set(false)">Categories</a>
          }

          @if (auth.isCustomer()) {
            <a routerLink="/prescriptions" routerLinkActive="active" (click)="menuOpen.set(false)">Prescriptions</a>
            <a routerLink="/orders" routerLinkActive="active" (click)="menuOpen.set(false)">My Orders</a>
            <a routerLink="/cart" routerLinkActive="active" class="cart-link" (click)="menuOpen.set(false)">
              Cart
              @if (cart.itemCount() > 0) {
                <span class="cart-badge">{{ cart.itemCount() }}</span>
              }
            </a>
          }

          @if (auth.isPharmacist()) {
            <a routerLink="/pharmacist" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }" (click)="menuOpen.set(false)">Dashboard</a>
            <a routerLink="/pharmacist/prescriptions" routerLinkActive="active" (click)="menuOpen.set(false)">Prescription Review</a>
            <a routerLink="/medicines" routerLinkActive="active" (click)="menuOpen.set(false)">Catalogue</a>
          }

          @if (auth.isAdmin()) {
            <a routerLink="/admin" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }" (click)="menuOpen.set(false)">Dashboard</a>
            <a routerLink="/admin/medicines" routerLinkActive="active" (click)="menuOpen.set(false)">Medicines</a>
            <a routerLink="/admin/categories" routerLinkActive="active" (click)="menuOpen.set(false)">Categories</a>
            <a routerLink="/admin/inventory" routerLinkActive="active" (click)="menuOpen.set(false)">Inventory</a>
            <a routerLink="/admin/orders" routerLinkActive="active" (click)="menuOpen.set(false)">Orders</a>
            <a routerLink="/admin/users" routerLinkActive="active" (click)="menuOpen.set(false)">Users</a>
          }

          <div class="nav-auth">
            @if (auth.isLoggedIn()) {
              <span class="user-pill">
                {{ auth.user()?.fullName }}
                <span class="role-chip">{{ auth.user()?.role }}</span>
              </span>
              <button type="button" class="btn btn-outline btn-sm" (click)="signOut()">Sign out</button>
            } @else {
              <a routerLink="/login" class="btn btn-outline btn-sm" (click)="menuOpen.set(false)">Login</a>
              <a routerLink="/register" class="btn btn-sm" (click)="menuOpen.set(false)">Register</a>
            }
          </div>
        </nav>
      </div>
    </header>
  `,
  styles: [`
    .nav-header {
      position: sticky;
      top: 0;
      z-index: 900;
      background: #ffffff;
      border-bottom: 1px solid var(--line);
      box-shadow: 0 2px 10px rgba(15, 123, 79, 0.05);
    }
    .nav-inner {
      display: flex;
      align-items: center;
      justify-content: space-between;
      min-height: 64px;
      gap: 16px;
    }
    .brand {
      display: inline-flex;
      align-items: center;
      gap: 10px;
      font-size: 19px;
      color: var(--ink);
      text-decoration: none;
      white-space: nowrap;
    }
    .brand strong { color: var(--brand); }
    .brand-icon {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 34px;
      height: 34px;
      border-radius: 9px;
      background: var(--brand);
      color: #fff;
      font-weight: 800;
      font-size: 22px;
      line-height: 1;
    }
    .nav-toggle {
      display: none;
      background: transparent;
      border: 1px solid var(--line);
      border-radius: 8px;
      padding: 6px 10px;
      font-size: 18px;
      cursor: pointer;
    }
    .nav-links {
      display: flex;
      align-items: center;
      gap: 16px;
      flex-wrap: wrap;
    }
    .nav-links > a {
      color: var(--muted);
      font-weight: 600;
      font-size: 14px;
      padding: 6px 4px;
      text-decoration: none;
      border-bottom: 2px solid transparent;
    }
    .nav-links > a:hover, .nav-links > a.active {
      color: var(--brand-dark);
      border-bottom-color: var(--brand);
    }
    .cart-link {
      display: inline-flex;
      align-items: center;
      gap: 5px;
    }
    .cart-badge {
      background: var(--brand);
      color: #fff;
      font-size: 11px;
      font-weight: 700;
      padding: 1px 7px;
      border-radius: 99px;
    }
    .nav-auth {
      display: flex;
      align-items: center;
      gap: 10px;
      margin-left: 8px;
    }
    .user-pill {
      font-size: 13px;
      font-weight: 600;
      color: var(--ink);
      display: inline-flex;
      align-items: center;
      gap: 6px;
    }
    .role-chip {
      font-size: 11px;
      padding: 2px 8px;
      border-radius: 99px;
      background: var(--brand-soft);
      color: var(--brand-dark);
    }
    @media (max-width: 900px) {
      .nav-toggle { display: inline-flex; }
      .nav-links {
        display: none;
        position: absolute;
        top: 64px;
        left: 0;
        right: 0;
        background: #fff;
        border-bottom: 1px solid var(--line);
        padding: 16px 20px;
        flex-direction: column;
        align-items: flex-start;
      }
      .nav-links.open { display: flex; }
      .nav-auth { margin-left: 0; padding-top: 8px; border-top: 1px solid var(--line); width: 100%; }
    }
  `],
})
export class NavbarComponent implements OnInit {
  auth = inject(AuthService);
  cart = inject(CartService);
  menuOpen = signal(false);

  ngOnInit(): void {
    if (this.auth.isLoggedIn() && this.auth.isCustomer()) {
      this.cart.loadCart().subscribe({ error: () => {} });
    }
  }

  signOut(): void {
    this.menuOpen.set(false);
    this.cart.resetLocal();
    this.auth.logout();
  }
}
