import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { RecipeApi, errorMessage } from './recipe-api';

describe('RecipeApi', () => {
  let api: RecipeApi;
  let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(RecipeApi);
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());
  it('encodes search and category as query parameters', () => {
    api.list('lemon & basil', 'Dinner').subscribe();
    const req = http.expectOne(r => r.url === '/api/recipes');
    expect(req.request.params.get('search')).toBe('lemon & basil');
    expect(req.request.params.get('category')).toBe('Dinner');
    req.flush([]);
  });
  it('uses PUT for edits and DELETE for removal', () => {
    const input = { title: 'Pasta', description: 'Good', ingredients: 'Pasta', instructions: 'Boil', category: 'Dinner', prepMinutes: 20, servings: 2 };
    api.save(input, 'recipe-id').subscribe();
    const edit = http.expectOne('/api/recipes/recipe-id');
    expect(edit.request.method).toBe('PUT');
    expect(edit.request.body).toEqual(input);
    edit.flush({ id: 'recipe-id', ...input });
    api.delete('recipe-id').subscribe();
    const remove = http.expectOne('/api/recipes/recipe-id');
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null);
  });
});

describe('API error messages', () => {
  it('identifies HTML returned instead of API JSON', () => {
    expect(errorMessage({ status: 200, error: { text: '<!doctype html><html><app-root></app-root></html>' } }))
      .toContain('development proxy');
  });
  it('explains an unavailable proxy target', () => {
    expect(errorMessage({ status: 504, error: '' })).toContain('API is running');
  });
  it('preserves server validation messages', () => {
    expect(errorMessage({ status: 400, error: { title: 'Title is required.' } })).toBe('Title is required.');
  });
});
