import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { firstValueFrom } from 'rxjs';
import { Recipe, RecipeApi, categories, errorMessage } from './recipe-api';

@Component({
  selector: 'app-recipe-editor', imports: [ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>{{ recipe ? 'Make it your own' : 'Something worth keeping' }}</h2>
    <mat-dialog-content><p>{{ recipe ? 'A little tweak can make a great recipe even better.' : 'Add a recipe to the shared cookbook.' }}</p>
      <form id="recipe-form" class="form-stack" [formGroup]="form" (ngSubmit)="save()">
        <mat-form-field appearance="outline"><mat-label>Recipe title</mat-label><input matInput formControlName="title" maxlength="100"><mat-error>A title is required.</mat-error></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>A short description</mat-label><textarea matInput formControlName="description" maxlength="500" rows="2"></textarea><mat-error>A description is required.</mat-error></mat-form-field>
        <div class="form-row"><mat-form-field appearance="outline"><mat-label>Category</mat-label><mat-select formControlName="category">@for (category of categories; track category) { <mat-option [value]="category">{{ category }}</mat-option> }</mat-select></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Minutes</mat-label><input matInput type="number" formControlName="prepMinutes" min="1" max="1440"><mat-error>Use 1–1440.</mat-error></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Servings</mat-label><input matInput type="number" formControlName="servings" min="1" max="100"><mat-error>Use 1–100.</mat-error></mat-form-field></div>
        <mat-form-field appearance="outline"><mat-label>Ingredients</mat-label><textarea matInput formControlName="ingredients" rows="5" maxlength="5000"></textarea><mat-hint>One ingredient per line</mat-hint><mat-error>Add at least one ingredient.</mat-error></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Instructions</mat-label><textarea matInput formControlName="instructions" rows="6" maxlength="10000"></textarea><mat-hint>One step per line</mat-hint><mat-error>Add cooking instructions.</mat-error></mat-form-field>
        @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
      </form>
    </mat-dialog-content>
    <mat-dialog-actions align="end"><button mat-button mat-dialog-close [disabled]="busy()">Cancel</button><button mat-flat-button type="submit" form="recipe-form" [disabled]="busy()">{{ busy() ? 'Saving…' : 'Save recipe' }}</button></mat-dialog-actions>
  `
})
export class RecipeEditorComponent {
  readonly recipe = inject<Recipe | null>(MAT_DIALOG_DATA); readonly categories = categories;
  private api = inject(RecipeApi); private ref = inject(MatDialogRef<RecipeEditorComponent>);
  readonly error = signal(''); readonly busy = signal(false);
  readonly form = inject(FormBuilder).nonNullable.group({
    title: [this.recipe?.title ?? '', [Validators.required, Validators.maxLength(100)]],
    description: [this.recipe?.description ?? '', [Validators.required, Validators.maxLength(500)]],
    category: [this.recipe?.category ?? 'Dinner', Validators.required],
    prepMinutes: [this.recipe?.prepMinutes ?? 20, [Validators.required, Validators.min(1), Validators.max(1440), Validators.pattern(/^\d+$/)]],
    servings: [this.recipe?.servings ?? 2, [Validators.required, Validators.min(1), Validators.max(100), Validators.pattern(/^\d+$/)]],
    ingredients: [this.recipe?.ingredients ?? '', [Validators.required, Validators.maxLength(5000)]],
    instructions: [this.recipe?.instructions ?? '', [Validators.required, Validators.maxLength(10000)]]
  });
  async save() {
    if (this.form.invalid || this.busy()) { this.form.markAllAsTouched(); return; }
    this.busy.set(true); this.ref.disableClose = true; this.error.set('');
    try { this.ref.close(await firstValueFrom(this.api.save(this.form.getRawValue(), this.recipe?.id))); }
    catch (error) { this.error.set(errorMessage(error)); }
    finally { this.busy.set(false); this.ref.disableClose = false; }
  }
}
