import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';

export const categories = ['Breakfast', 'Lunch', 'Dinner', 'Dessert', 'Snack'];
export interface RecipeInput { title: string; description: string; ingredients: string; instructions: string; category: string; prepMinutes: number; servings: number; }
export interface Recipe extends RecipeInput { id: string; ownerId: string; createdAt: string; }
export interface User { id: string; name: string; email: string; }
@Injectable({ providedIn: 'root' })
export class RecipeApi {
  private http = inject(HttpClient);
  list(search = '', category = '') { return this.http.get<Recipe[]>('/api/recipes', { params: new HttpParams().set('search', search).set('category', category) }); }
  get(id: string) { return this.http.get<Recipe>(`/api/recipes/${id}`); }
  save(input: RecipeInput, id?: string) { return id ? this.http.put<Recipe>(`/api/recipes/${id}`, input) : this.http.post<Recipe>('/api/recipes', input); }
  delete(id: string) { return this.http.delete<void>(`/api/recipes/${id}`); }
  csrf() { return this.http.get('/api/auth/csrf'); }
  me() { return this.http.get<User>('/api/auth/me'); }
  login(email: string, password: string) { return this.http.post<User>('/api/auth/login', { email, password }); }
  register(name: string, email: string, password: string) { return this.http.post<User>('/api/auth/register', { name, email, password }); }
  logout() { return this.http.post<void>('/api/auth/logout', {}); }
}
export function errorMessage(error: unknown): string {
  const response = error as { status?: number; error?: { title?: string; text?: string; errors?: Record<string, string[]> } };
  if (response.status === 200 && /<!doctype html|<html/i.test(response.error?.text ?? ''))
    return 'Received a web page instead of API data. Restart the Angular development server to load the development proxy configuration.';
  if (response.status === 0 || response.status === 502 || response.status === 504)
    return 'Cannot reach the API. Check that the API is running on port 5080 and try again.';
  if (response.status === 429) return 'Too many attempts. Please wait a minute and try again.';
  if (response.status === 401) return 'Please check your credentials or sign in again.';
  if (response.error?.errors) return Object.values(response.error.errors).flat().join(' ');
  return response.error?.title || 'Something went wrong. Please try again.';
}
