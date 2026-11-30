# Task Management API

A .NET 10 controller-based API with EF Core 10 SQLite storage, Clean Architecture, and xUnit tests.

## Setup and run

Install the .NET 10 SDK. From this `Output` directory:

```sh
dotnet restore TaskManagement.slnx
dotnet build TaskManagement.slnx
dotnet run --project src/TaskManagement.Api --urls http://localhost:5080
```

The application creates `tasks.db` in the API working directory automatically and seeds it on first startup. Configure `ConnectionStrings:Tasks` in `src/TaskManagement.Api/appsettings.json`, or override it with the `ConnectionStrings__Tasks` environment variable. `EnsureCreated` is intended for this demo's fresh database; schema evolution requires migrations or a new database.

## Demo users

| User | Email | X-User-Id |
| --- | --- | --- |
| Alex Demo | alex@example.test | 11111111-1111-1111-1111-111111111111 |
| Sam Demo | sam@example.test | 22222222-2222-2222-2222-222222222222 |

Alex receives three sample tasks; Sam starts with none. Restarting preserves changes and does not recreate deleted tasks. Header identification is a demo convention; anyone who knows a user ID can impersonate that user. Replace `ICurrentUser` and the identification middleware when introducing authentication.

## Endpoint examples

These commands use Bash syntax. On Windows, run them in Git Bash/WSL, or use `curl.exe` with the equivalent PowerShell quoting. Replace `4` with the ID returned by POST. Requests and responses use camelCase; statuses are `Todo`, `InProgress`, or `Done` strings.

```sh
# List (status is optional; page defaults to 1, pageSize to 20, maximum 100)
curl -i 'http://localhost:5080/api/tasks?status=Todo&page=1&pageSize=20' -H 'X-User-Id: 11111111-1111-1111-1111-111111111111'

# Create; response includes Location and the generated ID
curl -i http://localhost:5080/api/tasks -H 'X-User-Id: 11111111-1111-1111-1111-111111111111' -H 'Content-Type: application/json' -d '{"title":"Prepare demo","description":"Walk through the API","dueDate":"2099-01-01"}'

# Get
curl -i http://localhost:5080/api/tasks/4 -H 'X-User-Id: 11111111-1111-1111-1111-111111111111'

# Replace editable fields
curl -i -X PUT http://localhost:5080/api/tasks/4 -H 'X-User-Id: 11111111-1111-1111-1111-111111111111' -H 'Content-Type: application/json' -d '{"title":"Prepare demo","description":null,"status":"Done","dueDate":null}'

# Delete
curl -i -X DELETE http://localhost:5080/api/tasks/4 -H 'X-User-Id: 11111111-1111-1111-1111-111111111111'
```

Lists return `{ "items": [...], "page": 1, "pageSize": 20, "totalCount": 3 }`, ordered by due date (null last), then ID. A task contains `id`, `title`, `description`, `status`, `dueDate`, `userId`, `createdAtUtc`, and `updatedAtUtc`.

Missing, malformed, multiple, or nonexistent user identifiers return 401. Other users' tasks and missing IDs return 404. Invalid inputs return 400 with a field-keyed `errors` map. All error bodies use ProblemDetails, and unexpected errors return a generic 500 without internal exception details.

## Tests

```sh
dotnet test TaskManagement.slnx
```

Tests were written before implementation. The first application test compilation failed because its service and domain types did not yet exist. Tests use explicit Arrange/Act/Assert comments, NSubstitute repositories and services, and a fixed TimeProvider. Repository tests keep an in-memory SQLite connection open; the API test class creates an isolated temporary file database and removes it and its journal files on disposal. HTTP tests cover authorization, ownership, JSON errors, validation, pagination/filtering, generic 500 responses, and a complete CRUD lifecycle.

Nullable reference types and warnings-as-errors are enabled for every project. Packages are pinned; EF Core and MVC.Testing use .NET 10.0.11. No additional application libraries are used beyond the requested stack and its transitive dependencies.

## Design decisions

- Domain contains only entities/enums; Application depends only on Domain. Infrastructure implements persistence interfaces, and API is the composition root.
- Application services enforce all business validation and pass the current user ID into every task lookup; SQL applies the ownership filter before materializing results.
- A request-scoped `ICurrentUser` reads the header in its API adapter. Middleware checks user existence before MVC model binding, keeping controllers and services independent of headers.
- Title length is measured after trimming. Description length is measured as supplied; nonblank descriptions retain their spacing, and blank descriptions become null.
- PUT replaces editable fields, requires status, and permits any past due date on existing tasks. Missing optional fields clear their values. Unknown JSON fields are ignored, so client-supplied IDs/timestamps never affect persistence.
- All business errors are accumulated for successfully bound requests; malformed JSON/type errors are reported by MVC before the business layer runs. Validation keys use camelCase and root JSON errors use `body`.
- Missing/foreign tasks take precedence over business validation on PUT. Both produce identical 404 responses for syntactically valid bodies.
- UTC comes from TimeProvider. SQLite reads explicitly restore DateTimeKind.Utc; DateOnly uses System.Text.Json's ISO date support. New-task validation includes today's UTC date.
- Pagination is bounded to 100 items and rejects offsets beyond Int32 capacity. Count and page queries are separate, so concurrent writes may change totals between queries; writes use last-writer-wins semantics.
- Transactional initial seeding accompanies user creation, avoiding resurrection of deleted sample tasks. EnsureCreated and header identity suit the requested demo scope; production deployment needs schema migration and real authentication.

## Deliverables

`DELIVERABLES.md` contains the project tree, exact recreation commands, every source file, every test file, this README, and design decisions in the requested order. `CREATE.md` contains the CLI commands separately. The actual solution and all editable source files are alongside these documents.
