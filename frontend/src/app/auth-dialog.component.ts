import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { firstValueFrom } from 'rxjs';
import { RecipeApi, errorMessage } from './recipe-api';
import { CookbookStore } from './cookbook-store';

@Component({
  selector: 'app-auth-dialog', imports: [ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatInputModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>{{ registering() ? 'Create account' : 'Sign in' }}</h2>
    <mat-dialog-content>
      @if (!registering()) {
        <button mat-stroked-button type="button" (click)="fillDemoAccount()" [disabled]="busy()">Use demo account</button>
      }
      <form id="auth-form" [formGroup]="form" (ngSubmit)="submit()" class="form-stack">
        @if (registering()) { <mat-form-field appearance="outline"><mat-label>Your name</mat-label><input matInput formControlName="name" autocomplete="name" maxlength="80"></mat-form-field> }
        <mat-form-field appearance="outline"><mat-label>Email</mat-label><input matInput type="email" formControlName="email" autocomplete="email"><mat-error>Enter a valid email.</mat-error></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Password</mat-label><input matInput type="password" formControlName="password" [attr.autocomplete]="registering() ? 'new-password' : 'current-password'" maxlength="128"><mat-hint>{{ registering() ? 'At least 10 characters' : '' }}</mat-hint><mat-error>Password is required{{ registering() ? ' (10–128 characters)' : '' }}.</mat-error></mat-form-field>
        @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
      </form>
      <button mat-button (click)="toggle()" [disabled]="busy()">{{ registering() ? 'Already have an account? Sign in' : 'New here? Create an account' }}</button>
    </mat-dialog-content>
    <mat-dialog-actions align="end"><button mat-button mat-dialog-close [disabled]="busy()">Cancel</button><button mat-flat-button type="submit" form="auth-form" [disabled]="busy()">{{ busy() ? 'One moment…' : registering() ? 'Create account' : 'Sign in' }}</button></mat-dialog-actions>
  `
})
export class AuthDialogComponent {
  private api = inject(RecipeApi); private store = inject(CookbookStore); private ref = inject(MatDialogRef<AuthDialogComponent>);
  readonly registering = signal(false); readonly busy = signal(false); readonly error = signal('');
  readonly form = inject(FormBuilder).nonNullable.group({ name: [''], email: ['', [Validators.required, Validators.email]], password: ['', Validators.required] });
  fillDemoAccount() {
    this.form.patchValue({ email: 'demo@recipebook.local', password: 'RecipeBook123!' });
    this.error.set('');
  }
  toggle() {
    this.registering.update(v => !v); this.error.set('');
    this.form.controls.name.setValidators(this.registering() ? [Validators.required, Validators.maxLength(80)] : []);
    this.form.controls.password.setValidators(this.registering() ? [Validators.required, Validators.minLength(10), Validators.maxLength(128)] : [Validators.required]);
    this.form.controls.name.updateValueAndValidity(); this.form.controls.password.updateValueAndValidity();
  }
  async submit() {
    if (this.form.invalid || this.busy()) { this.form.markAllAsTouched(); return; }
    this.busy.set(true); this.ref.disableClose = true; this.error.set('');
    const { name, email, password } = this.form.getRawValue();
    try {
      await firstValueFrom(this.api.csrf());
      if (this.registering()) {
        await firstValueFrom(this.api.register(name, email, password));
        this.toggle(); // If login fails, retry login rather than creating the account twice.
      }
      await this.store.signedIn(await firstValueFrom(this.api.login(email, password)));
      this.ref.close(true);
    } catch (error) { this.error.set(errorMessage(error)); }
    finally { this.busy.set(false); this.ref.disableClose = false; }
  }
}
