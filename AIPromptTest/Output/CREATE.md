# Exact recreation commands

Run these in a new, empty directory using the .NET 10 SDK. The delivered solution already contains these projects; do not recreate them over the delivered files. After scaffolding, replace template files with the complete files in `DELIVERABLES.md`, including `Directory.Build.props` and test project files (which enable `IsTestProject`, the global Xunit using, and private test runner assets). Delete template `Class1.cs` files. The API uses the empty web template to avoid additional OpenAPI packages.

```sh
dotnet new sln --name TaskManagement --format slnx
dotnet new classlib --name TaskManagement.Domain --output src/TaskManagement.Domain --framework net10.0 --no-restore
dotnet new classlib --name TaskManagement.Application --output src/TaskManagement.Application --framework net10.0 --no-restore
dotnet new classlib --name TaskManagement.Infrastructure --output src/TaskManagement.Infrastructure --framework net10.0 --no-restore
dotnet new web --name TaskManagement.Api --output src/TaskManagement.Api --framework net10.0 --no-restore
dotnet new classlib --name TaskManagement.Application.Tests --output tests/TaskManagement.Application.Tests --framework net10.0 --no-restore
dotnet new classlib --name TaskManagement.Infrastructure.Tests --output tests/TaskManagement.Infrastructure.Tests --framework net10.0 --no-restore
dotnet new classlib --name TaskManagement.Api.Tests --output tests/TaskManagement.Api.Tests --framework net10.0 --no-restore

dotnet sln TaskManagement.slnx add src/TaskManagement.Domain src/TaskManagement.Application src/TaskManagement.Infrastructure src/TaskManagement.Api tests/TaskManagement.Application.Tests tests/TaskManagement.Infrastructure.Tests tests/TaskManagement.Api.Tests

dotnet add src/TaskManagement.Application reference src/TaskManagement.Domain
dotnet add src/TaskManagement.Infrastructure reference src/TaskManagement.Application
dotnet add src/TaskManagement.Api reference src/TaskManagement.Infrastructure
dotnet add tests/TaskManagement.Application.Tests reference src/TaskManagement.Application
dotnet add tests/TaskManagement.Infrastructure.Tests reference src/TaskManagement.Infrastructure
dotnet add tests/TaskManagement.Api.Tests reference src/TaskManagement.Api

dotnet add src/TaskManagement.Infrastructure package Microsoft.EntityFrameworkCore.Sqlite --version 10.0.11 --no-restore
dotnet add tests/TaskManagement.Application.Tests package Microsoft.NET.Test.Sdk --version 17.14.1 --no-restore
dotnet add tests/TaskManagement.Application.Tests package xunit --version 2.9.3 --no-restore
dotnet add tests/TaskManagement.Application.Tests package xunit.runner.visualstudio --version 3.1.4 --no-restore
dotnet add tests/TaskManagement.Application.Tests package NSubstitute --version 5.3.0 --no-restore
dotnet add tests/TaskManagement.Infrastructure.Tests package Microsoft.NET.Test.Sdk --version 17.14.1 --no-restore
dotnet add tests/TaskManagement.Infrastructure.Tests package xunit --version 2.9.3 --no-restore
dotnet add tests/TaskManagement.Infrastructure.Tests package xunit.runner.visualstudio --version 3.1.4 --no-restore
dotnet add tests/TaskManagement.Infrastructure.Tests package NSubstitute --version 5.3.0 --no-restore
dotnet add tests/TaskManagement.Api.Tests package Microsoft.NET.Test.Sdk --version 17.14.1 --no-restore
dotnet add tests/TaskManagement.Api.Tests package xunit --version 2.9.3 --no-restore
dotnet add tests/TaskManagement.Api.Tests package xunit.runner.visualstudio --version 3.1.4 --no-restore
dotnet add tests/TaskManagement.Api.Tests package NSubstitute --version 5.3.0 --no-restore
dotnet add tests/TaskManagement.Api.Tests package Microsoft.AspNetCore.Mvc.Testing --version 10.0.11 --no-restore

dotnet restore TaskManagement.slnx
dotnet build TaskManagement.slnx
dotnet test TaskManagement.slnx
dotnet run --project src/TaskManagement.Api --urls http://localhost:5080
```
