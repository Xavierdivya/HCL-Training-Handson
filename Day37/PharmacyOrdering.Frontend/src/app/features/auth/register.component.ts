import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="container auth-wrap">
      <div class="card auth-card">
        <h1>Create Customer Account</h1>
        <p class="muted">Register to order medicines, upload prescriptions, and track deliveries.</p>

        @if (error()) {
          <div class="alert alert-error">{{ error() }}</div>
        }

        <form [formGroup]="form" (ngSubmit)="submit()">
          <div class="field">
            <label for="fullName">Full Name</label>
            <input id="fullName" type="text" formControlName="fullName" placeholder="Jane Doe" />
          </div>

          <div class="field">
            <label for="email">Email Address</label>
            <input id="email" type="email" formControlName="email" placeholder="jane@example.com" />
          </div>

          <div class="field">
            <label for="phoneNumber">Phone Number (optional)</label>
            <input id="phoneNumber" type="tel" formControlName="phoneNumber" placeholder="+1 555 0123" />
          </div>

          <div class="field">
            <label for="password">Password</label>
            <input id="password" type="password" formControlName="password" placeholder="Min 8 chars, upper, lower, digit, symbol" />
            <span class="hint">Must be at least 8 characters with uppercase, lowercase, number, and special character.</span>
          </div>

          <div class="field">
            <label for="confirmPassword">Confirm Password</label>
            <input id="confirmPassword" type="password" formControlName="confirmPassword" />
          </div>

          <button type="submit" class="btn btn-block" [disabled]="loading() || form.invalid">
            {{ loading() ? 'Creating account...' : 'Create Account' }}
          </button>
        </form>

        <p class="auth-foot muted">
          Already have an account? <a routerLink="/login">Sign in</a>
        </p>
      </div>
    </div>
  `,
  styles: [`
    .auth-wrap { display: flex; justify-content: center; padding-top: 16px; }
    .auth-card { width: 100%; max-width: 460px; padding: 28px; }
    .auth-foot { margin-top: 16px; text-align: center; font-size: 14px; }
  `],
})
export class RegisterComponent {
  private fb = inject(FormBuilder);
  private auth = inject(AuthService);
  private toast = inject(ToastService);
  private router = inject(Router);

  loading = signal(false);
  error = signal('');

  form = this.fb.nonNullable.group({
    fullName: ['', [Validators.required, Validators.maxLength(120)]],
    email: ['', [Validators.required, Validators.email]],
    phoneNumber: [''],
    password: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', [Validators.required]],
  });

  submit(): void {
    if (this.form.invalid) return;
    const raw = this.form.getRawValue();
    if (raw.password !== raw.confirmPassword) {
      this.error.set('Password and confirmation password do not match.');
      return;
    }

    this.loading.set(true);
    this.error.set('');

    this.auth.register(raw).subscribe({
      next: (res) => {
        this.loading.set(false);
        this.toast.success(`Account created! Welcome, ${res.fullName}.`);
        this.router.navigateByUrl('/');
      },
      error: (err) => {
        this.loading.set(false);
        this.error.set(err.error?.message || 'Registration failed. Please check your details.');
      },
    });
  }
}
