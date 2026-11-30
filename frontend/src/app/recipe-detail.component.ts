import { Component, inject, signal } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { firstValueFrom } from 'rxjs';
import { Recipe, RecipeApi, errorMessage } from './recipe-api';

@Component({
  selector: 'app-recipe-detail', imports: [MatDialogModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>{{ data.recipe.title }}</h2>
    <mat-dialog-content>
      <div class="detail-meta">{{ data.recipe.category }} · {{ data.recipe.prepMinutes }} min · {{ data.recipe.servings }} servings</div>
      <p class="detail-description">{{ data.recipe.description }}</p>
      <h3>What you'll need</h3><ul class="ingredients">@for (line of lines(data.recipe.ingredients); track $index) { <li>{{ line }}</li> }</ul>
      <h3>Let's make it</h3><ol class="instructions">@for (line of lines(data.recipe.instructions); track $index) { <li>{{ stripNumber(line) }}</li> }</ol>
      @if (confirming()) { <div class="delete-confirm" role="alert"><strong>Delete this recipe?</strong><p>This permanently removes it from the cookbook.</p><button mat-button (click)="confirming.set(false)" [disabled]="busy()">Keep recipe</button><button mat-flat-button (click)="remove()" [disabled]="busy()">{{ busy() ? 'Deleting…' : 'Yes, delete' }}</button></div> }
      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
    </mat-dialog-content>
    <mat-dialog-actions><button mat-button mat-dialog-close [disabled]="busy()">Close</button><span class="spacer"></span>@if (data.owned && !confirming()) { <button mat-button (click)="confirming.set(true)">Delete</button><button mat-flat-button [mat-dialog-close]="'edit'">Edit recipe</button> }</mat-dialog-actions>
  `
})
export class RecipeDetailComponent {
  readonly data = inject<{ recipe: Recipe; owned: boolean }>(MAT_DIALOG_DATA);
  private api = inject(RecipeApi); private ref = inject(MatDialogRef<RecipeDetailComponent>);
  readonly confirming = signal(false); readonly busy = signal(false); readonly error = signal('');
  lines(text: string) { return text.split('\n').filter(line => line.trim()); }
  stripNumber(text: string) { return text.replace(/^\d+[.)]\s*/, ''); }
  async remove() {
    if (this.busy()) return;
    this.busy.set(true); this.ref.disableClose = true;
    try { await firstValueFrom(this.api.delete(this.data.recipe.id)); this.ref.close('deleted'); }
    catch (error) { this.error.set(errorMessage(error)); }
    finally { this.busy.set(false); this.ref.disableClose = false; }
  }
}
