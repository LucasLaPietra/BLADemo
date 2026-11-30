import { computed, inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Recipe, RecipeApi, User, errorMessage } from './recipe-api';

@Injectable({ providedIn: 'root' })
export class CookbookStore {
  private api = inject(RecipeApi);
  private request = 0;
  readonly recipes = signal<Recipe[]>([]);
  readonly user = signal<User | null>(null);
  readonly loading = signal(false);
  readonly ready = signal(false);
  readonly error = signal('');
  readonly search = signal('');
  readonly category = signal('');
  readonly mine = signal(false);
  readonly visible = computed(() => this.recipes().filter(r => !this.mine() || r.ownerId === this.user()?.id));
  async initialize() {
    let sessionError = '';
    try {
      await firstValueFrom(this.api.csrf());
      try { this.user.set(await firstValueFrom(this.api.me())); }
      catch (error) { if ((error as { status: number }).status !== 401) throw error; }
      this.ready.set(true);
    } catch (error) { sessionError = errorMessage(error); }
    await this.load();
    if (sessionError) this.error.set(sessionError);
  }
  async load() {
    const request = ++this.request;
    this.loading.set(true); this.error.set('');
    try {
      const recipes = await firstValueFrom(this.api.list(this.search(), this.category()));
      if (request === this.request) this.recipes.set(recipes);
    } catch (error) { if (request === this.request) this.error.set(errorMessage(error)); }
    finally { if (request === this.request) this.loading.set(false); }
  }
  async signedIn(user: User) {
    await firstValueFrom(this.api.csrf());
    this.user.set(user);
  }
  async logout() {
    try {
      await firstValueFrom(this.api.logout());
      this.user.set(null); this.mine.set(false);
      await firstValueFrom(this.api.csrf());
    } catch (error) { this.error.set(errorMessage(error)); }
  }
}
