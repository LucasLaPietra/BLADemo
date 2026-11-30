import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError, Subject } from 'rxjs';
import { RecipeApi, Recipe, errorMessage } from './recipe-api';
import { CookbookStore } from './cookbook-store';
import { RecipeEditorComponent } from './recipe-editor.component';
import { AuthDialogComponent } from './auth-dialog.component';
import { RecipeDetailComponent } from './recipe-detail.component';
import { AppComponent } from './app.component';

const recipe: Recipe = { id: 'r1', ownerId: 'u1', title: 'Pasta', description: 'Good food', category: 'Dinner', ingredients: 'Pasta\nLemon', instructions: '1. Boil\n2. Serve', prepMinutes: 20, servings: 2, createdAt: '' };
const user = { id: 'u1', name: 'Cook', email: 'cook@example.com' };

describe('Cookbook state', () => {
  let api: { list: ReturnType<typeof vi.fn>; csrf: ReturnType<typeof vi.fn>; me: ReturnType<typeof vi.fn>; logout: ReturnType<typeof vi.fn> };
  let store: CookbookStore;
  beforeEach(() => {
    api = { list: vi.fn(() => of([recipe])), csrf: vi.fn(() => of({})), me: vi.fn(() => throwError(() => ({ status: 401 }))), logout: vi.fn(() => of(null)) };
    TestBed.configureTestingModule({ providers: [{ provide: RecipeApi, useValue: api }] });
    store = TestBed.inject(CookbookStore);
  });
  it('loads public recipes when the visitor is anonymous', async () => {
    await store.initialize();
    expect(store.user()).toBeNull(); expect(store.ready()).toBe(true); expect(store.visible()).toEqual([recipe]);
  });
  it('filters my recipes and clears the filter on logout', async () => {
    await store.initialize(); await store.signedIn(user); store.mine.set(true);
    expect(store.visible()).toHaveLength(1);
    store.user.set({ ...user, id: 'other' }); expect(store.visible()).toHaveLength(0);
    await store.logout(); expect(store.mine()).toBe(false); expect(store.user()).toBeNull();
  });
  it('ignores stale search responses', async () => {
    const old = new Subject<Recipe[]>(); const latest = new Subject<Recipe[]>();
    api.list.mockReturnValueOnce(old).mockReturnValueOnce(latest);
    const first = store.load(); const second = store.load();
    latest.next([recipe]); await second; old.next([]); await first;
    expect(store.recipes()).toEqual([recipe]); expect(store.loading()).toBe(false);
  });
  it('exposes connection errors and ends loading', async () => {
    api.list.mockReturnValue(throwError(() => ({ status: 0 })));
    await store.load(); expect(store.error()).toContain('Cannot reach'); expect(store.loading()).toBe(false);
  });
});

describe('Recipe editor', () => {
  const ref = { close: vi.fn(), disableClose: false };
  const api = { save: vi.fn(() => of(recipe)) };
  beforeEach(() => {
    vi.clearAllMocks();
    TestBed.configureTestingModule({ providers: [{ provide: MAT_DIALOG_DATA, useValue: null }, { provide: MatDialogRef, useValue: ref }, { provide: RecipeApi, useValue: api }] });
  });
  it('blocks empty forms and renders accessible field labels', async () => {
    const fixture = TestBed.createComponent(RecipeEditorComponent); fixture.detectChanges();
    await fixture.componentInstance.save(); expect(api.save).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Ingredients');
  });
  it('saves valid data and closes with the result', async () => {
    const fixture = TestBed.createComponent(RecipeEditorComponent);
    fixture.componentInstance.form.patchValue(recipe);
    await fixture.componentInstance.save();
    expect(api.save).toHaveBeenCalled(); expect(ref.close).toHaveBeenCalledWith(recipe);
  });
  it('rejects fractional preparation time', () => {
    const fixture = TestBed.createComponent(RecipeEditorComponent);
    fixture.componentInstance.form.patchValue({ ...recipe, prepMinutes: 1.5 });
    expect(fixture.componentInstance.form.invalid).toBe(true);
  });
});

describe('Authentication dialog', () => {
  it('registers, logs in, refreshes the session and closes', async () => {
    const api = { csrf: vi.fn(() => of({})), register: vi.fn(() => of(user)), login: vi.fn(() => of(user)) };
    const store = { signedIn: vi.fn(async () => {}) }; const ref = { close: vi.fn(), disableClose: false };
    TestBed.configureTestingModule({ providers: [{ provide: RecipeApi, useValue: api }, { provide: CookbookStore, useValue: store }, { provide: MatDialogRef, useValue: ref }] });
    const fixture = TestBed.createComponent(AuthDialogComponent); const component = fixture.componentInstance;
    component.toggle(); component.form.setValue({ name: 'Cook', email: user.email, password: 'LongPassword123!' });
    fixture.detectChanges(); await component.submit();
    expect(api.register).toHaveBeenCalledWith('Cook', user.email, 'LongPassword123!');
    expect(store.signedIn).toHaveBeenCalledWith(user); expect(ref.close).toHaveBeenCalledWith(true);
  });
});

describe('Recipe detail', () => {
  it('requires an explicit confirmation before deleting', async () => {
    const api = { delete: vi.fn(() => of(null)) }; const ref = { close: vi.fn(), disableClose: false };
    TestBed.configureTestingModule({ providers: [{ provide: MAT_DIALOG_DATA, useValue: { recipe, owned: true } }, { provide: RecipeApi, useValue: api }, { provide: MatDialogRef, useValue: ref }] });
    const fixture = TestBed.createComponent(RecipeDetailComponent); fixture.detectChanges();
    const buttons = Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[];
    buttons.find(button => button.textContent?.trim() === 'Delete')!.click(); fixture.detectChanges();
    expect(api.delete).not.toHaveBeenCalled(); expect(fixture.nativeElement.textContent).toContain('Yes, delete');
    await fixture.componentInstance.remove(); expect(api.delete).toHaveBeenCalledWith('r1'); expect(ref.close).toHaveBeenCalledWith('deleted');
  });
});

describe('Application shell', () => {
  it('renders the collection and category filters', async () => {
    TestBed.configureTestingModule({ providers: [{ provide: RecipeApi, useValue: { csrf: () => of({}), me: () => of(user), list: () => of([recipe]) } }] });
    const fixture = TestBed.createComponent(AppComponent); fixture.detectChanges();
    await vi.waitFor(() => { fixture.detectChanges(); expect(fixture.nativeElement.textContent).toContain('Pasta'); });
    expect(fixture.nativeElement.querySelectorAll('.filters button').length).toBe(6);
    expect(fixture.nativeElement.querySelector('input[type="search"]').getAttribute('aria-label')).toBeTruthy();
  });
  it('formats validation errors for display', () => {
    expect(errorMessage({ error: { errors: { title: ['Title required'] } } })).toBe('Title required');
  });
});
