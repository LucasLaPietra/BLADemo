import { Component, inject, OnInit, OnDestroy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { CookbookStore } from './cookbook-store';
import { Recipe, RecipeApi, categories, errorMessage } from './recipe-api';
import { AuthDialogComponent } from './auth-dialog.component';
import { RecipeEditorComponent } from './recipe-editor.component';
import { RecipeDetailComponent } from './recipe-detail.component';
import { firstValueFrom } from 'rxjs';

@Component({ selector: 'app-root', imports: [FormsModule, MatButtonModule, MatProgressBarModule], templateUrl: './app.component.html' })
export class AppComponent implements OnInit, OnDestroy {
  readonly store = inject(CookbookStore); readonly categories = categories;
  private dialog = inject(MatDialog); private snack = inject(MatSnackBar); private api = inject(RecipeApi);
  private timer?: ReturnType<typeof setTimeout>;
  readonly symbols: Record<string, string> = { Breakfast: '🥞', Lunch: '🥗', Dinner: '🍝', Dessert: '🍪', Snack: '🍇' };
  ngOnInit() { void this.store.initialize(); }
  ngOnDestroy() { clearTimeout(this.timer); }
  search(value: string) { this.store.search.set(value); clearTimeout(this.timer); this.timer = setTimeout(() => void this.store.load(), 250); }
  filter(category: string) { this.store.category.set(category); void this.store.load(); }
  reset() { this.store.search.set(''); this.store.category.set(''); this.store.mine.set(false); void this.store.load(); }
  signIn(addAfter = false) {
    this.dialog.open(AuthDialogComponent, { width: '460px', maxWidth: '95vw' }).afterClosed().subscribe(success => {
      if (success) { this.snack.open('Welcome to your kitchen.', 'Close', { duration: 3000 }); if (addAfter) this.edit(); }
    });
  }
  edit(recipe?: Recipe) {
    if (!this.store.user()) { this.signIn(true); return; }
    this.dialog.open(RecipeEditorComponent, { data: recipe ?? null, width: '660px', maxWidth: '95vw' }).afterClosed().subscribe(saved => {
      if (saved) { void this.store.load(); this.snack.open(recipe ? 'Recipe updated.' : 'Recipe added to the cookbook.', 'Close', { duration: 3500 }); }
    });
  }
  async open(recipe: Recipe) {
    try {
      const fresh = await firstValueFrom(this.api.get(recipe.id));
      this.dialog.open(RecipeDetailComponent, { data: { recipe: fresh, owned: fresh.ownerId === this.store.user()?.id }, width: '640px', maxWidth: '95vw' }).afterClosed().subscribe(action => {
        if (action === 'edit') this.edit(fresh);
        if (action === 'deleted') { void this.store.load(); this.snack.open('Recipe deleted.', 'Close', { duration: 3000 }); }
      });
    } catch (error) { this.snack.open(errorMessage(error), 'Close', { duration: 5000 }); }
  }
}
