# The Recipe Book

A small, complete recipe collection built with C#/.NET 10, ASP.NET Core MVC and Web API controllers, EF Core/SQLite, and Angular 21 Material. Browse without signing in; register or log in to create recipes and manage your own contributions.

## Start locally

Prerequisites: .NET 10 SDK, Node.js 24, npm, and two terminals. No separate database service is required.

From the repository root, start the backend:

```powershell
dotnet restore RecipeBook.slnx
dotnet run --project src/RecipeBook.Api
```

In another terminal:

```powershell
cd frontend
npm.cmd ci
npm.cmd start
```

Open **http://localhost:4200**. The backend listens on **http://localhost:5080**. Angular proxies `/api` and `/about` to the backend so cookies and CSRF protection work on the same origin. On Linux/macOS use `npm` instead of `npm.cmd`. The Windows suffix also avoids PowerShell execution-policy restrictions on `npm.ps1`.

The development launch profile enables demo seeding. SQLite creates `src/RecipeBook.Api/App_Data/recipes.db` on first startup; it contains separate `Users` and `Recipes` tables. Data protection keys are kept in `App_Data/keys`. These runtime files are ignored by Git. If the CLI cannot write to your profile, set `$env:DOTNET_CLI_HOME = "$PWD/artifacts/dotnet"` before invoking dotnet.

## Demo account

| Field | Value |
| --- | --- |
| Email | `demo@recipebook.local` |
| Password | `RecipeBook123!` |
| Name | Alex Morgan |

Six complete recipes are seeded once with this account as owner. Use **Sign in → New here? Create an account** to register another cook. Registration stores the user, then the frontend logs in through the separate login endpoint. Passwords are salted and hashed, never stored in plaintext or returned by the API. The demo password above is intentionally public; demo seeding defaults off outside Development.

## Try the workflow

1. Browse, search for an ingredient, or select a category.
2. Open a recipe to read ingredients and numbered steps.
3. Sign in with the demo account, or register your own account.
4. Choose **Add a recipe**, fill the form, and save.
5. Open your new recipe, edit it, and reload to verify persistence.
6. Delete it and confirm the prompt. Other cooks' recipes have no edit/delete controls, and the API independently enforces ownership.
7. Sign out. Reading remains available; mutations require authentication.

## Run verification

```powershell
dotnet test RecipeBook.slnx
cd frontend
npm.cmd test
npm.cmd run build
npx.cmd playwright test
```

The browser suite needs Google Chrome installed; `playwright.config.ts` uses the `chrome` channel. It launches a real ASP.NET server on port 5085, serves the built Angular app, and uses a unique SQLite database under `artifacts/`. Run the backend tests/build and Angular build first. The server shuts down when the suite ends. Browser tests cover registration, login, CRUD, reload persistence, logout, seeded login, and a 390px mobile layout. They save screenshots in `artifacts/`. No real user account or production data is touched.

Backend tests use xUnit, fakes for application/controller units, real SQLite for persistence constraints, and WebApplicationFactory for full HTTP contracts. Frontend tests use Vitest, Angular TestBed, and HttpTestingController.
## Build a single-server distribution

```powershell
powershell -ExecutionPolicy Bypass -File scripts/publish.ps1
cd artifacts/publish
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:SeedDemo = 'true'
dotnet RecipeBook.Api.dll --urls http://localhost:5080
```

Open **http://localhost:5080**. The script builds Angular, publishes .NET, and copies browser assets into `wwwroot`. `/about` is a Razor MVC page; `/` is the Angular application. For production, use `Production`, HTTPS, `SeedDemo=false`, a persistent writable data directory, and appropriate protection for the data-protection keys. The production session cookie requires HTTPS. This submission is configured as a local demo, not a hosted deployment.

An optional Windows smoke check is `powershell -ExecutionPolicy Bypass -File scripts/smoke.ps1`, run from the repository root after publishing. It temporarily uses ports 5080 and 4200, registers a uniquely named test cook in the published demo database, checks account/session persistence after a server restart, verifies the development proxy, and stops its servers. That test account remains in the local demo database as evidence of persistence.

You can override the database with `ConnectionStrings__Recipes="Data Source=/absolute/path/recipes.db"`; create its parent directory first. Existing SQLite files are preserved. `EnsureCreated` is suitable for this initial schema; it does not migrate an existing database after schema changes.

## API reference

Recipes and identity are two separate API resources/controllers in one host.

| Method | Endpoint | Access / response |
| --- | --- | --- |
| GET | `/api/recipes?search=lemon&category=Dinner` | Public; 200 array, case-insensitive title/ingredient search |
| GET | `/api/recipes/{id}` | Public; 200 recipe or 404 |
| POST | `/api/recipes` | Authenticated + CSRF; 201 and Location |
| PUT | `/api/recipes/{id}` | Owner + CSRF; 200 updated recipe |
| DELETE | `/api/recipes/{id}` | Owner + CSRF; 204 |
| GET | `/api/auth/csrf` | Public; 200 token and CSRF cookies |
| POST | `/api/auth/register` | Public + CSRF; 201 user; 409 duplicate email |
| POST | `/api/auth/login` | Public + CSRF; 200 user and HttpOnly session cookie; 401 bad credentials |
| GET | `/api/auth/me` | Authenticated; 200 safe user profile |
| POST | `/api/auth/logout` | Authenticated + CSRF; 204, clears session cookie |
| GET | `/about` | Public MVC Razor view |

Unauthenticated protected requests return 401, ownership violations 403, invalid business input 400, and missing recipes 404. Rule errors use Problem Details; malformed input uses MVC validation Problem Details. CSRF failures return 400. Login/registration share a limit of 20 requests per IP per minute (429 when exceeded).

Recipe request body (POST and PUT):

```json
{
  "title": "Lemon pasta",
  "description": "A quick dinner",
  "ingredients": "250 g pasta\n1 lemon",
  "instructions": "1. Boil pasta.\n2. Toss with lemon.",
  "category": "Dinner",
  "prepMinutes": 20,
  "servings": 2
}
```

Valid categories: Breakfast, Lunch, Dinner, Dessert, Snack. Title: 1–100 characters; description: 1–500; ingredients: 1–5000; instructions: 1–10000; preparation time: integer 1–1440; servings: integer 1–100. Blank/whitespace-only text is rejected. Registration takes `{ "name", "email", "password" }`; login takes `{ "email", "password" }`. Passwords must have 10–128 characters on registration.

For direct API clients, preserve cookies, GET `/api/auth/csrf`, and send its `token` as the `X-XSRF-TOKEN` header on each unsafe request. Fetch a fresh token after login/logout because tokens are identity-bound. Angular does this automatically through the API service and its built-in XSRF support.

## Submission documents

- [USERSTORY.md](USERSTORY.md): informal story and acceptance criteria.

```text
src/RecipeBook.Domain          Entities and business invariants
src/RecipeBook.Application     Use cases and infrastructure interfaces
src/RecipeBook.Infrastructure  EF Core, repositories, hashing, demo seed
src/RecipeBook.Api             MVC/API controllers, auth, composition root
tests/RecipeBook.Tests         Unit, SQLite, and HTTP integration tests
frontend/src/app               Angular components, API service, signal store
frontend/e2e                   Real-browser acceptance tests
```

## AI Prompt test

For the second part of the exercize, **Generative AI tools**, there is a file inside the AIPromptTest folder called [Prompt.txt](AIPromptTest/Prompt.txt).
There you can check the complete prompt, written using **spec driven prompting** and a variant of **RISEN** prompting framework.
You can check the output of this prompts inside of the Output folder.