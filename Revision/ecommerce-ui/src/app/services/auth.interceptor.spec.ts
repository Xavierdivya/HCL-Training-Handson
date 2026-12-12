
import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import {
  provideHttpClient,
  withInterceptors
} from '@angular/common/http';
import { HttpClient } from '@angular/common/http';
import { Router, provideRouter } from '@angular/router';
import { authInterceptor } from './auth.interceptor';
import { TokenService } from './token';

describe('AuthInterceptor', () => {
  let httpMock: HttpTestingController;
  let tokenService: TokenService;
  let http: HttpClient;
  let router: Router;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        TokenService,
        provideRouter([]),
        provideHttpClient(
          withInterceptors([authInterceptor])
        ),
        provideHttpClientTesting()
      ]
    });

    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    tokenService = TestBed.inject(TokenService);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    httpMock.verify();
    tokenService.removeToken();
  });

  it('should be created', () => {
    expect(authInterceptor).toBeTruthy();
  });

  it('should attach JWT token to request when token exists', () => {
    tokenService.saveToken('sample-jwt-token');

    http.get('/api/products').subscribe();

    const req = httpMock.expectOne('/api/products');

    expect(req.request.headers.get('Authorization'))
      .toBe('Bearer sample-jwt-token');

    req.flush([]);
  });

  it('should not attach Authorization header when token does not exist', () => {
    http.get('/api/products').subscribe();

    const req = httpMock.expectOne('/api/products');

    expect(req.request.headers.has('Authorization')).toBe(false);

    req.flush([]);
  });

  it('should clear session and redirect to login on 401 from protected API', () => {
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    tokenService.saveToken('expired-token');

    http.get('/api/products').subscribe({
      next: () => { throw new Error('Expected 401'); },
      error: (err) => {
        expect(err.status).toBe(401);
      }
    });

    const req = httpMock.expectOne('/api/products');
    req.flush({ message: 'Unauthorized' }, { status: 401, statusText: 'Unauthorized' });

    expect(tokenService.getToken()).toBeNull();
    expect(navigateSpy).toHaveBeenCalledWith(['/login']);
  });
});