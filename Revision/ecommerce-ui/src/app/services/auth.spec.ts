
import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { AuthService } from './auth';

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;

  const apiUrl = 'http://localhost:5259/api/auth';

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        AuthService,
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should send registration request', () => {
    const registerData = {
      name: 'Divya',
      email: 'divya@example.com',
      password: 'Password123'
    };

    service.register(registerData).subscribe(response => {
      expect(response).toEqual({ message: 'Registration successful' });
    });

    const req = httpMock.expectOne(`${apiUrl}/register`);

    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(registerData);

    req.flush({ message: 'Registration successful' });
  });

  it('should send login request', () => {
    const loginData = {
      email: 'divya@example.com',
      password: 'Password123'
    };

    const mockResponse = {
      token: 'sample-jwt-token',
      name: 'Divya',
      email: 'divya@example.com',
      role: 'Customer' as const
    };

    service.login(loginData).subscribe(response => {
      expect(response).toEqual(mockResponse);
    });

    const req = httpMock.expectOne(`${apiUrl}/login`);

    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(loginData);

    req.flush(mockResponse);
  });

  it('should handle registration API errors', () => {
    service.register({
      name: 'Divya',
      email: 'divya@example.com',
      password: 'Password123'
    }).subscribe({
      next: () => { throw new Error('Expected an error'); },
      error: error => {
        expect(error.status).toBe(409);
      }
    });

    const req = httpMock.expectOne(`${apiUrl}/register`);

    req.flush(
      { message: 'Email already exists' },
      { status: 409, statusText: 'Conflict' }
    );
  });

  it('should handle invalid login credentials', () => {
    service.login({
      email: 'divya@example.com',
      password: 'WrongPassword'
    }).subscribe({
      next: () => { throw new Error('Expected an error'); },
      error: error => {
        expect(error.status).toBe(401);
      }
    });

    const req = httpMock.expectOne(`${apiUrl}/login`);

    req.flush(
      { message: 'Invalid credentials' },
      { status: 401, statusText: 'Unauthorized' }
    );
  });

  it('should clear token and user session on logout', () => {
    sessionStorage.setItem('auth_token', 'sample-jwt-token');
    sessionStorage.setItem(
      'auth_user',
      JSON.stringify({ name: 'Divya', email: 'divya@example.com', role: 'Customer' })
    );

    service.logout();

    expect(sessionStorage.getItem('auth_token')).toBeNull();
    expect(sessionStorage.getItem('auth_user')).toBeNull();
  });
});