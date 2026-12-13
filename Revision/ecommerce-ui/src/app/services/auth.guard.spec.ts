
import { TestBed } from '@angular/core/testing';
import { Router, UrlTree, provideRouter } from '@angular/router';

import { authGuard } from './auth.guard';
import { TokenService } from './token';

describe('AuthGuard', () => {
  let tokenService: TokenService;
  let router: Router;

  beforeEach(() => {
    sessionStorage.clear();

    TestBed.configureTestingModule({
      providers: [
        TokenService,
        provideRouter([])
      ]
    });

    tokenService = TestBed.inject(TokenService);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    sessionStorage.clear();
  });

  function createJwt(expOffsetSeconds: number): string {
    const header = btoa(JSON.stringify({ alg: 'HS256', typ: 'JWT' }));
    const payload = btoa(JSON.stringify({
      role: 'Customer',
      exp: Math.floor(Date.now() / 1000) + expOffsetSeconds
    }));
    return `${header}.${payload}.sample-signature`;
  }

  it('should allow access when valid token exists', () => {
    tokenService.saveToken(createJwt(3600));

    const result = TestBed.runInInjectionContext(() =>
      authGuard({} as any, {} as any)
    );

    expect(result).toBe(true);
  });

  it('should block access when token does not exist', () => {
    const result = TestBed.runInInjectionContext(() =>
      authGuard({} as any, {} as any)
    );

    expect(router.serializeUrl(result as UrlTree)).toBe('/login');
  });

  it('should block access and clear storage when token is expired', () => {
    tokenService.saveToken(createJwt(-60));

    const result = TestBed.runInInjectionContext(() =>
      authGuard({} as any, {} as any)
    );

    expect(router.serializeUrl(result as UrlTree)).toBe('/login');
    expect(tokenService.getToken()).toBeNull();
  });

  it('should block access and clear storage when token is invalid', () => {
    tokenService.saveToken('invalid-token');

    const result = TestBed.runInInjectionContext(() =>
      authGuard({} as any, {} as any)
    );

    expect(router.serializeUrl(result as UrlTree)).toBe('/login');
    expect(tokenService.getToken()).toBeNull();
  });
});
