
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter } from '@angular/router';
import { Login } from './login';
import { TokenService } from '../../services/token';

describe('Login', () => {
  let component: Login;
  let fixture: ComponentFixture<Login>;
  let httpMock: HttpTestingController;
  let tokenService: TokenService;
  let router: Router;

  const apiUrl = 'http://localhost:5259/api/auth/login';

  beforeEach(async () => {
    sessionStorage.clear();

    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(Login);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
    tokenService = TestBed.inject(TokenService);
    router = TestBed.inject(Router);
    await fixture.whenStable();
  });

  afterEach(() => {
    httpMock.verify();
    sessionStorage.clear();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should have an invalid form initially', () => {
    expect(component.loginForm.invalid).toBe(true);
  });

  it('should validate required fields', () => {
    component.loginForm.setValue({
      email: '',
      password: ''
    });

    expect(component.loginForm.invalid).toBe(true);
  });

  it('should reject an invalid email', () => {
    component.loginForm.controls.email.setValue('invalid-email');

    expect(component.loginForm.controls.email.invalid).toBe(true);
  });

  it('should accept valid login details', () => {
    component.loginForm.setValue({
      email: 'divya@example.com',
      password: 'Password123'
    });

    expect(component.loginForm.valid).toBe(true);
  });

  it('should mark fields as touched when submitting an invalid form', () => {
    component.onSubmit();

    expect(component.loginForm.invalid).toBe(true);
    expect(component.loginForm.controls.email.touched).toBe(true);
  });

  it('should log in Customer, store token and user, and navigate to /catalogue', () => {
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    component.loginForm.setValue({
      email: 'divya@example.com',
      password: 'Password123'
    });

    component.onSubmit();

    const req = httpMock.expectOne(apiUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({
      email: 'divya@example.com',
      password: 'Password123'
    });

    req.flush({
      token: 'jwt-customer-token',
      name: 'Divya',
      email: 'divya@example.com',
      role: 'Customer'
    });

    expect(component.loading).toBe(false);
    expect(tokenService.getToken()).toBe('jwt-customer-token');
    expect(tokenService.getUser()).toEqual({
      name: 'Divya',
      email: 'divya@example.com',
      role: 'Customer'
    });
    expect(navigateSpy).toHaveBeenCalledWith(['/catalogue']);
  });

  it('should log in Admin, store token and user, and navigate to /products', () => {
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    component.loginForm.setValue({
      email: 'admin@ecommerce.com',
      password: 'AdminPassword123'
    });

    component.onSubmit();

    const req = httpMock.expectOne(apiUrl);
    req.flush({
      token: 'jwt-admin-token',
      name: 'ECommerce Admin',
      email: 'admin@ecommerce.com',
      role: 'Admin'
    });

    expect(tokenService.getToken()).toBe('jwt-admin-token');
    expect(tokenService.getRole()).toBe('Admin');
    expect(navigateSpy).toHaveBeenCalledWith(['/products']);
  });

  it('should display error message on invalid credentials', () => {
    component.loginForm.setValue({
      email: 'divya@example.com',
      password: 'WrongPassword'
    });

    component.onSubmit();

    const req = httpMock.expectOne(apiUrl);
    req.flush(
      { message: 'Invalid email or password.' },
      { status: 401, statusText: 'Unauthorized' }
    );

    expect(component.loading).toBe(false);
    expect(component.errorMessage).toBe('Invalid email or password.');
    expect(tokenService.getToken()).toBeNull();
  });
});
