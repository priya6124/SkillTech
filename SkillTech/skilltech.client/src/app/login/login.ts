import { Component, signal } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { ApiErrorInfo, LoginPortal } from '../core/auth/auth.models';
import { AuthService } from '../core/auth/auth.service';

@Component({
  selector: 'app-login',
  standalone: false,
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login {
  readonly form: FormGroup;
  readonly portal = signal<LoginPortal>('student');
  readonly showPassword = signal(false);
  readonly isSubmitting = signal(false);
  readonly error = signal<ApiErrorInfo | null>(null);

  readonly portals: ReadonlyArray<{ id: LoginPortal; label: string }> = [
    { id: 'student', label: 'Student' },
    { id: 'trainer', label: 'Trainer' },
    { id: 'all', label: 'Admin / Staff' },
  ];

  constructor(
    private readonly fb: FormBuilder,
    private readonly authService: AuthService,
    private readonly router: Router
  ) {
    this.form = this.fb.group({
      email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
      password: ['', [Validators.required, Validators.maxLength(128)]],
    });
  }

  selectPortal(portal: LoginPortal): void {
    this.portal.set(portal);
    this.error.set(null);
  }

  togglePasswordVisibility(): void {
    this.showPassword.update((v) => !v);
  }

  get emailControl() {
    return this.form.controls['email'];
  }

  get passwordControl() {
    return this.form.controls['password'];
  }

  get portalEndpointLabel(): string {
    switch (this.portal()) {
      case 'student':
        return 'Sign in with your learner account.';
      case 'trainer':
        return 'Sign in with your approved trainer account.';
      default:
        return 'Sign in with an administrator or any active SkillTech account.';
    }
  }

  onSubmit(): void {
    this.error.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const email = String(this.emailControl.value ?? '').trim();
    const password = String(this.passwordControl.value ?? '');

    this.isSubmitting.set(true);
    this.authService
      .login({ email, password }, this.portal())
      .pipe(finalize(() => this.isSubmitting.set(false)))
      .subscribe({
        next: (response) => {
          this.router.navigate([this.authService.getDashboardRoute(response.user)]);
        },
        error: (err) => {
          this.error.set(AuthService.extractError(err));
        },
      });
  }
}
