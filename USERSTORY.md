# A little book of everyday recipes

As a home cook, I want a software application to collect recipes so I can find a food option, remember my changes, and share my favorites.

I want to browse the shared cookbook without an account. When I register or sign in, I want to add a recipe with a title, description, ingredients, instructions, category, preparation time, and servings. I want to edit or delete my own recipes, but nobody else's. My account and recipes must survive an application restart.

## Acceptance criteria

1. A visitor sees seeded recipes, searches by title or ingredient, filters by category, and opens full instructions.
2. Registration stores a unique normalized email and a password hash; login returns a secure session, never the hash.
3. Invalid input produces useful validation feedback; duplicate registration returns a conflict and bad credentials return unauthorized.
4. An authenticated cook creates a recipe, sees it in the collection, updates it, and confirms before deleting it.
5. Anonymous writes fail; another cook cannot change someone else's recipe. Missing recipes return 404.
6. Recipes and users are persisted in separate SQLite tables with primary keys and a foreign key between them.
7. The Material interface works on phones and desktops and shows loading, empty, success, and error states.
8. Automated tests cover domain rules, use cases, SQLite persistence, API contracts, authentication, ownership, and frontend behavior.
