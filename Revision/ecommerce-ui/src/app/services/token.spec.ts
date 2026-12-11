
import { TestBed } from '@angular/core/testing';
import { TokenService } from './token';

describe('TokenService', () => {
  let service: TokenService;

  function createJwt(payload: Record<string, unknown>): string {
    const header = btoa(JSON.stringify({ alg: 'HS256', typ: 'JWT' }));
    const body = btoa(JSON.stringify(payload));
    return `${header}.${body}.sample-signature`;
  }

  beforeEach(() => {
    sessionStorage.clear();

    TestBed.configureTestingModule({
      providers: [TokenService]
    });

    service = TestBed.inject(TokenService);
  });

  afterEach(() => {
    sessionStorage.clear();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should save token in session storage', () => {
    service.saveToken('sample-jwt-token');

    expect(sessionStorage.getItem('auth_token'))
      .toBe('sample-jwt-token');
  });

  it('should retrieve saved token', () => {
    sessionStorage.setItem('auth_token', 'sample-jwt-token');

    expect(service.getToken()).toBe('sample-jwt-token');
  });

  it('should return null when token does not exist', () => {
    expect(service.getToken()).toBeNull();
  });

  it('should save and retrieve user details and role', () => {
    service.saveUser({
      name: 'Divya',
      email: 'divya@example.com',
      role: 'Customer'
    });

    expect(service.getUser()).toEqual({
      name: 'Divya',
      email: 'divya@example.com',
      role: 'Customer'
    });
    expect(service.getRole()).toBe('Customer');
  });

  it('should remove token and user from session storage', () => {
    service.saveToken('sample-jwt-token');
    service.saveUser({
      name: 'Divya',
      email: 'divya@example.com',
      role: 'Customer'
    });

    service.removeToken();

    expect(sessionStorage.getItem('auth_token')).toBeNull();
    expect(sessionStorage.getItem('auth_user')).toBeNull();
  });

  it('should return true when user has a valid non-expired JWT token', () => {
    const validToken = createJwt({
      role: 'Customer',
      exp: Math.floor(Date.now() / 1000) + 3600
    });
    service.saveToken(validToken);

    expect(service.isLoggedIn()).toBe(true);
  });

  it('should return false when user is not logged in', () => {
    expect(service.isLoggedIn()).toBe(false);
  });

  it('should reject and remove an expired JWT token', () => {
    const expiredToken = createJwt({
      role: 'Customer',
      exp: Math.floor(Date.now() / 1000) - 60
    });
    service.saveToken(expiredToken);

    expect(service.isLoggedIn()).toBe(false);
    expect(service.getToken()).toBeNull();
  });

  it('should reject and remove a malformed token', () => {
    service.saveToken('not-a-valid-jwt');

    expect(service.isLoggedIn()).toBe(false);
    expect(service.getToken()).toBeNull();
  });
});