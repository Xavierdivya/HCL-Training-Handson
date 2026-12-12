
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';

import { roleGuard } from './role.guard';
import { TokenService } from './token';

describe('RoleGuard', () => {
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

  function createToken(role: string, expOffsetSeconds = 3600): string {
    const header = btoa(JSON.stringify({ alg: 'HS256', typ: 'JWT' }));
    const payload = btoa(JSON.stringify({
      role,
      exp: Math.floor(Date.now() / 1000) + expOffsetSeconds
    }));

    return `${header}.${payload}.sample-signature`;
  }

  it('should allow Admin access', () => {
    tokenService.saveToken(createToken('Admin'));

    const result = TestBed.runInInjectionContext(() =>
      roleGuard(['Admin'])({} as any, {} as any)
    );

    expect(result).toBe(true);
  });

  it('should allow Customer access when Customer role is permitted', () => {
    tokenService.saveToken(createToken('Customer'));

    const result = TestBed.runInInjectionContext(() =>
      roleGuard(['Customer'])({} as any, {} as any)
    );

    expect(result).toBe(true);
  });

  it('should block Customer from Admin-only access', () => {
    tokenService.saveToken(createToken('Customer'));

    const navigateCalls: any[][] = [];
    router.navigate = ((commands: any[]) => {
      navigateCalls.push(commands);
      return Promise.resolve(true);
    }) as any;

    const result = TestBed.runInInjectionContext(() =>
      roleGuard(['Admin'])({} as any, {} as any)
    );

    expect(result).toBe(false);
    expect(navigateCalls).toContainEqual(['/customers']);
  });

  it('should remove invalid token and redirect to login', () => {
    tokenService.saveToken('invalid-token');

    const navigateCalls: any[][] = [];
    router.navigate = ((commands: any[]) => {
      navigateCalls.push(commands);
      return Promise.resolve(true);
    }) as any;

    const result = TestBed.runInInjectionContext(() =>
      roleGuard(['Admin'])({} as any, {} as any)
    );

    expect(result).toBe(false);
    expect(tokenService.getToken()).toBeNull();
    expect(navigateCalls).toContainEqual(['/login']);
  });

  it('should remove expired token and redirect to login', () => {
    tokenService.saveToken(createToken('Admin', -120));

    const navigateCalls: any[][] = [];
    router.navigate = ((commands: any[]) => {
      navigateCalls.push(commands);
      return Promise.resolve(true);
    }) as any;

    const result = TestBed.runInInjectionContext(() =>
      roleGuard(['Admin'])({} as any, {} as any)
    );

    expect(result).toBe(false);
    expect(tokenService.getToken()).toBeNull();
    expect(navigateCalls).toContainEqual(['/login']);
  });
});