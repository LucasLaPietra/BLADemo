# The Recipe Book
### Good food. Worth keeping.

Recipe CRUD, user registration and login, Angular Material, ASP.NET MVC/Web API, and SQLite.

---

## The user story

> As a home cook, I want a calm place to collect recipes so I can find a reliable dinner, remember my changes, and share my favorites.

Browse without an account. Sign in to contribute. Edit or delete your own recipes. Keep accounts and recipes across restarts.

The full informal story and acceptance criteria are in [USERSTORY.md](USERSTORY.md).

---

## A short product tour

- Public collection with title/ingredient search and category filters.
- Full recipe details: ingredients, steps, preparation time, servings.
- Registration, login, and session restoration.
- Validated add/edit forms and explicit deletion confirmation.
- Responsive desktop and mobile layout.

---

## Clean Architecture

```text
Angular → ASP.NET MVC / Web API → Application → Domain
                    ↓                 ↑
               Infrastructure ────────┘
                    ↓
                  SQLite
```

Domain validates recipe invariants. Application enforces ownership and orchestrates repositories. Infrastructure supplies EF Core and password hashing. API translates HTTP and wires dependencies.

---

## Data and API

Two tables: Users and Recipes, each with a GUID primary key and several fields. Unique email and an owner foreign key enforce consistency.

Recipe API: GET collection/detail, POST create, PUT update, DELETE remove.

Identity API: register, login, current user, logout, CSRF token. Public and protected endpoints are tested independently.

---

## Authentication and validation

Salted password hashes, safe user response DTOs, HttpOnly session cookies, CSRF validation, owner-only writes, and authentication rate limiting.

Rules live in the domain/application layers and are repeated in frontend forms for immediate feedback. HTTP status codes communicate validation, authentication, ownership, conflict, and missing-record failures.

---

## Test-driven development

Start with a failing expectation, add the smallest working slice, then refine.

Domain/use-case tests went from missing implementation to eight passing cases. HTTP tests first returned 404 against an empty API, then passed after implementation. Frontend HTTP tests first failed for the missing service, then passed with the typed client.

Additional tests cover SQLite constraints, password handling, components, stale search responses, real-browser CRUD, registration, and mobile layout. See [TDD.md](TDD.md).

Verified: **20 backend tests, 13 Angular tests, and 2 Chrome acceptance tests passed**. The release package and a server-restart persistence smoke test also passed.

---

## Live demo

1. Open the cookbook and search for “lemon”.
2. Sign in: `demo@recipebook.local` / `RecipeBook123!`.
3. Add a recipe, edit its title, reload, and open it again.
4. Delete it using the confirmation prompt.
5. Register another cook and demonstrate that other cooks' recipes cannot be changed.
6. Show the tests and the SQLite data model.

---

## Tradeoffs and next steps

SQLite and one host keep setup simple. Ingredients and steps are text rather than normalized sub-records. There is no paging or concurrent-edit conflict detection. EnsureCreated bootstraps the initial schema; migrations are the next step for schema evolution.

For public deployment: HTTPS, protected data/key storage, email verification/recovery, and operational monitoring. Design rationale is recorded in [DESIGN_CHOICES.md](DESIGN_CHOICES.md).

---

## Submission

Runnable source, seeded credentials and recipes, automated tests, setup instructions, user story, design decisions, TDD record, and this presentation are included.

Start with [README.md](README.md).
