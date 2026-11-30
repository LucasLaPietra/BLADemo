# TDD and verification record

## Story-driven slices

The story in USERSTORY.md supplied the acceptance criteria. Tests were written first for three implementation slices; additional component, security, and persistence regression coverage followed. This record describes actual observations rather than claiming that every line of the application was written in a strict red/green cycle.

| Slice | Red observation | Green observation |
| --- | --- | --- |
| Recipe domain and application | RecipeTests referenced missing Recipe, RecipeInput, RecipeService, and repository interfaces; the test build failed. | Implemented entities, validation, ownership, and use cases; all 8 initial tests passed. |
| HTTP acceptance | Against the empty ASP.NET host, all 4 API tests failed with 404 responses where authentication, reads, and mutations were expected. | Implemented controllers, persistence, cookies, antiforgery, and error translation; all HTTP tests passed. |
| Angular HTTP client | RecipeApi tests failed compilation because the service was absent. | Implemented the typed service and API contracts; both initial tests passed. |

The first restore was blocked by sandbox networking. After network access, NuGet reported a vulnerable native SQLite dependency; pinning a patched native package resolved restoration. The first full HTTP run encountered the restricted Windows Event Log provider; console-only logging removed that environment dependency.

## Regression and acceptance coverage

- Domain: identity, trimming, invalid required fields, numeric bounds, and atomic validation before update.
- Application: missing recipes, owner checks, valid updates/deletion, normalized registration, duplicate users, invalid registrations, credential validation, and current-user lookup.
- Infrastructure: real SQLite CRUD across contexts, unique email, foreign-key enforcement, case-insensitive ingredient search, category filtering, idempotent demo seed, salted hashing, and password verification.
- API: real HTTP public reads, protected writes, register/login/me/logout, safe user responses, Location on creation, CRUD, invalid input, 401/403/404/409 behavior, and missing CSRF tokens.
- Controller units: recipe result types and MVC view response.
- Angular: request parameters and verbs, anonymous initialization, own-recipe filtering, logout, out-of-order search responses, connection errors, form validation, registration/login orchestration, deletion confirmation, and shell rendering.
- Browser: anonymous browsing, search, registration, sign-in, create/edit, reload persistence, confirmed delete, sign-out, demo login, and a 390px layout without horizontal overflow.

One Angular rendering test initially checked before asynchronous initialization settled; it now waits for the rendered recipe. The first browser run exposed an incorrect search expectation (three seeded recipes contain lemon, not four) and a selector matching both the header and dialog sign-in buttons. Those test defects were corrected. Screenshot review also found an unsupported blueberry glyph, which was replaced with a supported fruit glyph.

## Verified results

On November 30, 2026:

| Check | Result |
| --- | --- |
| `dotnet test RecipeBook.slnx --no-restore` | 20 passed, 0 failed |
| `npm.cmd test` | 13 passed, 0 failed |
| `npm.cmd run build` | Production Angular build succeeded; about 564 kB initial raw JS/CSS |
| `npx.cmd playwright test` | 2 passed against real ASP.NET + SQLite + Google Chrome |
| `scripts/publish.ps1` | Release .NET publish and Angular asset packaging succeeded |
| `scripts/smoke.ps1` | Published frontend, MVC page, registered account/session persistence across a process restart, and development proxy passed |

Browser artifacts are generated at `artifacts/cookbook-desktop.png` and `artifacts/cookbook-mobile.png`; they are intentionally ignored by Git. Browser test databases are isolated under `artifacts/`, and WebApplicationFactory test databases are cleaned up after use. Browser teardown needed process permissions in this restricted Windows environment; the successful run started and stopped its own server normally.

No percentage-based coverage claim is made. Tests are representative behavioral coverage across all layers, not proof of every possible edge case. Manual assistive-technology testing, multi-instance concurrency, production load tests, and public hosting are outside this local submission.
