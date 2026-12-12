
import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './services/auth';
import { AuthUser, TokenService } from './services/token';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
  private authService = inject(AuthService);
  private tokenService = inject(TokenService);
  private router = inject(Router);

  title = 'ecommerce-ui';

  isLoggedIn(): boolean {
    return this.tokenService.hasToken() && this.tokenService.isTokenValid();
  }

  currentUser(): AuthUser | null {
    return this.tokenService.currentUser() ?? this.tokenService.getUser();
  }

  isAdmin(): boolean {
    if (!this.isLoggedIn()) {
      return false;
    }
    const token = this.tokenService.getToken();
    const tokenRole = token ? this.tokenService.getRoleFromToken(token) : null;
    return (tokenRole ?? this.currentUser()?.role) === 'Admin';
  }

  logout(): void {
    this.authService.logout();
    this.router.navigate(['/login']);
  }
}
