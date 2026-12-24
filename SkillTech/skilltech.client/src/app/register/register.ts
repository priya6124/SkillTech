import { Component, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import {
  ApiErrorInfo,
  RegisterAccountType,
  TrainerRegistrationResponse,
} from '../core/auth/auth.models';
import { AuthService } from '../core/auth/auth.service';

function passwordPolicyValidator(control: AbstractControl): ValidationErrors | null {
  const value = String(control.value ?? '');
  if (!value) {
    return null;
  }

  const errors: ValidationErrors = {};
  if (value.length < 8) {
    errors['minLength8'] = true;
  }
  if (!/[A-Z]/.test(value)) {
    errors['uppercase'] = true;
  }
  if (!/[a-z]/.test(value)) {
    errors['lowercase'] = true;
  }
  if (!/\d/.test(value)) {
    errors['digit'] = true;
  }

  return Object.keys(errors).length ? errors : null;
}

function passwordsMatchValidator(group: AbstractControl): ValidationErrors | null {
  const password = group.get('password')?.value ?? '';
  const confirmPassword = group.get('confirmPassword')?.value ?? '';
  if (!confirmPassword) {
    return null;
  }
  return password === confirmPassword ? null : { passwordMismatch: true };
}

function detectTimeZone(): string {
  try {
    return Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC';
  } catch {
    return 'UTC';
  }
}

@Component({
  selector: 'app-register',
  standalone: false,
  styleUrl: './register.css',
  templateUrl: './register.html',
})
export class Register {
  readonly form: FormGroup;
  readonly accountType = signal<RegisterAccountType>('student');
  readonly showPassword = signal(false);
  readonly showConfirmPassword = signal(false);
  readonly isSubmitting = signal(false);
  readonly error = signal<ApiErrorInfo | null>(null);
  readonly trainerSubmission = signal<TrainerRegistrationResponse | null>(null);

  readonly timeZones: readonly string[] = this.buildTimeZoneList();

  constructor(
    private readonly fb: FormBuilder,
    private readonly authService: AuthService,
    private readonly router: Router
  ) {
    this.form = this.fb.group(
      {
        displayName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(120)]],
        email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
        phoneNumber: ['', [Validators.maxLength(32), Validators.pattern(/^[+()\d\s-]{6,32}$/)]],
        timeZoneId: [detectTimeZone(), [Validators.maxLength(64)]],
        password: ['', [Validators.required, Validators.maxLength(128), passwordPolicyValidator]],
        confirmPassword: ['', [Validators.required]],
      },
      { validators: passwordsMatchValidator }
    );
  }

  selectAccountType(type: RegisterAccountType): void {
    this.accountType.set(type);
    this.error.set(null);
  }

  togglePasswordVisibility(): void {
    this.showPassword.update((v) => !v);
  }

  toggleConfirmPasswordVisibility(): void {
    this.showConfirmPassword.update((v) => !v);
  }

  get displayNameControl() {
    return this.form.controls['displayName'];
  }

  get emailControl() {
    return this.form.controls['email'];
  }

  get phoneNumberControl() {
    return this.form.controls['phoneNumber'];
  }

  get timeZoneIdControl() {
    return this.form.controls['timeZoneId'];
  }

  get passwordControl() {
    return this.form.controls['password'];
  }

  get confirmPasswordControl() {
    return this.form.controls['confirmPassword'];
  }

  get passwordValue(): string {
    return String(this.passwordControl.value ?? '');
  }

  get hasMinLength(): boolean {
    return this.passwordValue.length >= 8;
  }

  get hasUppercase(): boolean {
    return /[A-Z]/.test(this.passwordValue);
  }

  get hasLowercase(): boolean {
    return /[a-z]/.test(this.passwordValue);
  }

  get hasDigit(): boolean {
    return /\d/.test(this.passwordValue);
  }

  onSubmit(): void {
    this.error.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const rawPhone = String(this.phoneNumberControl.value ?? '').trim();
    const rawTimeZone = String(this.timeZoneIdControl.value ?? '').trim();

    const payload = {
      displayName: String(this.displayNameControl.value ?? '').trim(),
      email: String(this.emailControl.value ?? '').trim(),
      password: String(this.passwordControl.value ?? ''),
      phoneNumber: rawPhone || null,
      timeZoneId: rawTimeZone || 'UTC',
    };

    this.isSubmitting.set(true);

    if (this.accountType() === 'trainer') {
      this.authService
        .registerTrainer(payload)
        .pipe(finalize(() => this.isSubmitting.set(false)))
        .subscribe({
          next: (response) => {
            this.trainerSubmission.set(response);
          },
          error: (err) => {
            this.error.set(AuthService.extractError(err));
          },
        });
      return;
    }

    this.authService
      .registerStudent(payload)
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

  private buildTimeZoneList(): string[] {
    const detected = detectTimeZone();
    const defaults = [
      'UTC',
      'Asia/Kolkata',
      'America/New_York',
      'America/Chicago',
      'America/Denver',
      'America/Los_Angeles',
      'Europe/London',
      'Europe/Paris',
      'Europe/Berlin',
      'Asia/Dubai',
      'Asia/Singapore',
      'Asia/Tokyo',
      'Australia/Sydney',
    ];
    return Array.from(new Set([detected, ...defaults]));
  }
}
