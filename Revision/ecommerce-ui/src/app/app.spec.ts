
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { Router, provideRouter } from '@angular/router';
import { App } from './app';
import { TokenService } from './services/token';

describe('App', () => {
  let tokenService: TokenService;
  let router: Router;

  function createJwt(role: string): string {
    const header = btoa(JSON.stringify({ alg: 'HS256', typ: 'JWT' }));
    const payload = btoa(JSON.stringify({
      role,
      exp: Math.floor(Date.now() / 1000) + 3600
    }));
    return `${header}.${payload}.sample-signature`;
  }

  beforeEach(async () => {
    sessionStorage.clear();

    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([]), provideHttpClient()]
    }).compileComponents();

    tokenService = TestBed.inject(TokenService);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    sessionStorage.clear();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;

    expect(app).toBeTruthy();
  });

  it('should render the router outlet', () => {
    const fixture = TestBed.createComponent(App);

    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('router-outlet'))
      .toBeTruthy();
  });

  it('should show Login and Register links when logged out', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();

    const navText = fixture.nativeElement.querySelector('.nav-links')?.textContent ?? '';
    expect(navText).toContain('Login');
    expect(navText).toContain('Register');
    expect(navText).not.toContain('Logout');
    expect(navText).not.toContain('Products');
  });

  it('should show catalogue and cart navigation for Customer role', () => {
    tokenService.saveToken(createJwt('Customer'));
    tokenService.saveUser({ name: 'Divya', email: 'divya@example.com', role: 'Customer' });

    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();

    const navText = fixture.nativeElement.querySelector('.nav-links')?.textContent ?? '';
    expect(navText).toContain('Catalogue');
    expect(navText).toContain('Cart');
    expect(navText).not.toContain('Customers');
    expect(navText).toContain('Divya (Customer)');
    expect(navText).toContain('Logout');
    expect(navText).not.toContain('Categories');
    expect(navText).not.toContain('Products');
  });

  it('should show Admin navigation for Admin role and clear session on logout', () => {
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    tokenService.saveToken(createJwt('Admin'));
    tokenService.saveUser({ name: 'Admin User', email: 'admin@ecommerce.com', role: 'Admin' });

    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();

    const navText = fixture.nativeElement.querySelector('.nav-links')?.textContent ?? '';
    expect(navText).toContain('Customers');
    expect(navText).toContain('Categories');
    expect(navText).toContain('Products');
    expect(navText).toContain('Dashboard');
    expect(navText).toContain('Inventory');

    fixture.componentInstance.logout();

    expect(tokenService.getToken()).toBeNull();
    expect(tokenService.getUser()).toBeNull();
    expect(navigateSpy).toHaveBeenCalledWith(['/login']);
  });
});
