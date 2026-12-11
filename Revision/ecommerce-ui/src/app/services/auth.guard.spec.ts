
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideRouter } from '@angular/router';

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
    let navigateArguments: any[] | undefined;
    router.navigate = ((commands: any[]) => {
      navigateArguments = commands;
      return Promise.resolve(true);
    }) as typeof router.navigate;

    const result = TestBed.runInInjectionContext(() =>
      authGuard({} as any, {} as any)
    );

    expect(result).toBe(false);
    expect(navigateArguments).toEqual(['/login']);
  });

  it('should block access and clear storage when token is expired', () => {
    tokenService.saveToken(createJwt(-60));

    let navigateArguments: any[] | undefined;
    router.navigate = ((commands: any[]) => {
      navigateArguments = commands;
      return Promise.resolve(true);
    }) as typeof router.navigate;

    const result = TestBed.runInInjectionContext(() =>
      authGuard({} as any, {} as any)
    );

    expect(result).toBe(false);
    expect(tokenService.getToken()).toBeNull();
    expect(navigateArguments).toEqual(['/login']);
  });

  it('should block access and clear storage when token is invalid', () => {
    tokenService.saveToken('invalid-token');

    let navigateArguments: any[] | undefined;
    router.navigate = ((commands: any[]) => {
      navigateArguments = commands;
      return Promise.resolve(true);
    }) as typeof router.navigate;

    const result = TestBed.runInInjectionContext(() =>
      authGuard({} as any, {} as any)
    );

    expect(result).toBe(false);
    expect(tokenService.getToken()).toBeNull();
    expect(navigateArguments).toEqual(['/login']);
  });
});
