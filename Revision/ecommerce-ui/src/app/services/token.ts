
import { Injectable, signal } from '@angular/core';

export interface AuthUser {
  name: string;
  email: string;
  role: string;
}

@Injectable({
  providedIn: 'root'
})
export class TokenService {
  private readonly TOKEN_KEY = 'auth_token';
  private readonly USER_KEY = 'auth_user';

  readonly currentUser = signal<AuthUser | null>(this.readUserFromStorage());
  readonly hasToken = signal<boolean>(this.getToken() !== null);

  private readUserFromStorage(): AuthUser | null {
    const user = sessionStorage.getItem(this.USER_KEY);
    if (!user) {
      return null;
    }
    try {
      return JSON.parse(user) as AuthUser;
    } catch {
      sessionStorage.removeItem(this.USER_KEY);
      return null;
    }
  }

  saveToken(token: string): void {
    sessionStorage.setItem(this.TOKEN_KEY, token);
    this.hasToken.set(true);
  }

  getToken(): string | null {
    return sessionStorage.getItem(this.TOKEN_KEY);
  }

  saveUser(user: AuthUser): void {
    sessionStorage.setItem(this.USER_KEY, JSON.stringify(user));
    this.currentUser.set(user);
  }

  getUser(): AuthUser | null {
    const user = this.readUserFromStorage();
    if (this.currentUser()?.email !== user?.email || this.currentUser()?.role !== user?.role) {
      this.currentUser.set(user);
    }
    return user;
  }

  getRole(): string | null {
    const storedRole = this.getUser()?.role;
    if (storedRole) {
      return storedRole;
    }
    const token = this.getToken();
    return token ? this.getRoleFromToken(token) : null;
  }

  removeToken(): void {
    sessionStorage.removeItem(this.TOKEN_KEY);
    sessionStorage.removeItem(this.USER_KEY);
    this.hasToken.set(false);
    this.currentUser.set(null);
  }

  decodeTokenPayload(token: string): Record<string, unknown> | null {
    try {
      const parts = token.split('.');
      if (parts.length !== 3 || parts.some(part => !part)) {
        return null;
      }

      const base64Url = parts[1];
      const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
      const padded = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), '=');
      const decoded = JSON.parse(atob(padded));

      return decoded && typeof decoded === 'object' ? (decoded as Record<string, unknown>) : null;
    } catch {
      return null;
    }
  }

  getRoleFromToken(token: string): string | null {
    const payload = this.decodeTokenPayload(token);
    if (!payload) {
      return null;
    }

    const role =
      payload['role'] ??
      payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'];

    return typeof role === 'string' ? role : null;
  }

  isTokenValid(token: string | null = this.getToken()): boolean {
    if (!token) {
      return false;
    }

    const payload = this.decodeTokenPayload(token);
    if (!payload) {
      return false;
    }

    const exp = payload['exp'];
    if (typeof exp !== 'number' || !Number.isFinite(exp)) {
      return false;
    }

    return exp * 1000 > Date.now();
  }

  isLoggedIn(): boolean {
    const token = this.getToken();
    if (!token) {
      return false;
    }

    if (!this.isTokenValid(token)) {
      this.removeToken();
      return false;
    }

    return true;
  }
}
