import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Login } from './login';

describe('Login', () => {
  let component: Login;
  let fixture: ComponentFixture<Login>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Login],
    }).compileComponents();

    fixture = TestBed.createComponent(Login);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should display the login heading', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h3')?.textContent).toContain('Enrollora Login');
  });

  it('should display the email input', () => {
  const compiled = fixture.nativeElement as HTMLElement;
  const emailInput = compiled.querySelector('input[type="email"]');

  expect(emailInput).toBeTruthy();
});

  it('should display the password input', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    const passwordInput = compiled.querySelector('input[type="password"]');
    
    expect(passwordInput).toBeTruthy();
  });

  it('should display the login button', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    const loginButton = compiled.querySelector('button[type="submit"]');  
    
    expect(loginButton).toBeTruthy();
  });   

  it('should disable login button initilly', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    const loginButton = compiled.querySelector('button[type="submit"]') as HTMLButtonElement;
    
    expect(loginButton.disabled).toBe(true);
  });

  
  it('should mark email input as required',() => {
    const compiled = fixture.nativeElement as HTMLElement;
    const emailInput = compiled.querySelector('input[type="email"]') as HTMLInputElement;

    expect(emailInput.required).toBe(true);
  });

  it('should mark password input as required',() => {
    const compiled = fixture.nativeElement as HTMLElement;
    const passwordInput = compiled.querySelector('input[type="password"]') as HTMLInputElement; 

    expect(passwordInput.required).toBe(true);
  });

it('should reject invalid email format', async () => {
  const compiled = fixture.nativeElement as HTMLElement;
  const emailInput = compiled.querySelector('input[type="email"]') as HTMLInputElement;

  emailInput.value = 'invalid-email';
  emailInput.dispatchEvent(new Event('input'));

  await fixture.whenStable();
  fixture.detectChanges();

  const loginButton = compiled.querySelector('button[type="submit"]') as HTMLButtonElement;

  expect(loginButton.disabled).toBe(true);
});

it('should enable login button when valid email and password are provided', async () => {
  const compiled = fixture.nativeElement as HTMLElement;
  const emailInput = compiled.querySelector('input[type="email"]') as HTMLInputElement;
  const passwordInput = compiled.querySelector('input[type="password"]') as HTMLInputElement;

  emailInput.value = 'valid@example.com';
  passwordInput.value = 'validpassword';

  emailInput.dispatchEvent(new Event('input'));
  passwordInput.dispatchEvent(new Event('input'));

  await fixture.whenStable();
  fixture.detectChanges();

  const loginButton = compiled.querySelector('button[type="submit"]') as HTMLButtonElement;

  expect(loginButton.disabled).toBe(false);
});
});
