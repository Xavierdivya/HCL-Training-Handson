
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter } from '@angular/router';
import { Register } from './register';

describe('Register', () => {
  let component: Register;
  let fixture: ComponentFixture<Register>;
  let httpMock: HttpTestingController;
  let router: Router;

  const apiUrl = 'http://localhost:5259/api/auth/register';

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Register],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(Register);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    await fixture.whenStable();
  });

  afterEach(() => {
    vi.useRealTimers();
    httpMock.verify();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should have an invalid form initially', () => {
    expect(component.registerForm.invalid).toBe(true);
  });

  it('should validate required fields', () => {
    component.registerForm.setValue({
      name: '',
      email: '',
      password: '',
      confirmPassword: ''
    });

    expect(component.registerForm.invalid).toBe(true);
  });

  it('should reject an invalid email', () => {
    component.registerForm.controls.email.setValue('invalid-email');

    expect(component.registerForm.controls.email.invalid).toBe(true);
  });

  it('should reject passwords shorter than 8 characters', () => {
    component.registerForm.controls.password.setValue('abc123');

    expect(component.registerForm.controls.password.hasError('minlength')).toBe(true);
  });

  it('should reject mismatched passwords', () => {
    component.registerForm.setValue({
      name: 'Divya',
      email: 'divya@example.com',
      password: 'Password123',
      confirmPassword: 'Password456'
    });

    expect(component.registerForm.hasError('passwordMismatch')).toBe(true);
  });

  it('should accept valid registration details', () => {
    component.registerForm.setValue({
      name: 'Divya',
      email: 'divya@example.com',
      password: 'Password123',
      confirmPassword: 'Password123'
    });

    expect(component.registerForm.valid).toBe(true);
  });

  it('should mark fields as touched when submitting an invalid form', () => {
    component.onSubmit();

    expect(component.registerForm.controls.name.touched).toBe(true);
  });

  it('should register successfully and redirect to login', () => {
    vi.useFakeTimers();
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    component.registerForm.setValue({
      name: 'Divya',
      email: 'divya@example.com',
      password: 'Password123',
      confirmPassword: 'Password123'
    });

    component.onSubmit();

    const req = httpMock.expectOne(apiUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({
      name: 'Divya',
      email: 'divya@example.com',
      password: 'Password123'
    });

    req.flush({ message: 'Registration successful.' });

    expect(component.loading).toBe(false);
    expect(component.successMessage).toBe('Registration successful.');
    expect(component.errorMessage).toBe('');

    vi.advanceTimersByTime(1000);
    expect(navigateSpy).toHaveBeenCalledWith(['/login']);
  });

  it('should display duplicate email error on 409 conflict', () => {
    component.registerForm.setValue({
      name: 'Divya',
      email: 'divya@example.com',
      password: 'Password123',
      confirmPassword: 'Password123'
    });

    component.onSubmit();

    const req = httpMock.expectOne(apiUrl);
    req.flush(
      { message: 'Email address is already registered.' },
      { status: 409, statusText: 'Conflict' }
    );

    expect(component.loading).toBe(false);
    expect(component.errorMessage).toBe('Email address is already registered.');
    expect(component.successMessage).toBe('');
  });

  it('should display fallback error message when registration fails', () => {
    component.registerForm.setValue({
      name: 'Divya',
      email: 'divya@example.com',
      password: 'Password123',
      confirmPassword: 'Password123'
    });

    component.onSubmit();

    const req = httpMock.expectOne(apiUrl);
    req.flush({}, { status: 500, statusText: 'Server Error' });

    expect(component.loading).toBe(false);
    expect(component.errorMessage).toBe('Registration failed. Please try again.');
  });
});