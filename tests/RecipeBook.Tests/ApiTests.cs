using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RecipeBook.Application;

namespace RecipeBook.Tests;

public sealed class TestHost : WebApplicationFactory<Program>
{
    private readonly string database = Path.Combine(Path.GetTempPath(), $"recipes-{Guid.NewGuid()}.db");
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Recipes"] = $"Data Source={database};Pooling=False",
            ["SeedDemo"] = "true"
        }));
    }
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) foreach (var suffix in new[] { "", "-wal", "-shm" }) File.Delete(database + suffix);
    }
}

public class ApiTests
{
    [Fact]
    public void Dependency_injection_shares_repositories_within_a_unit_of_work_only()
    {
        using var host = new TestHost();
        using var first = host.Services.CreateScope();
        using var second = host.Services.CreateScope();
        var work = first.ServiceProvider.GetRequiredService<IUnitOfWork>();
        Assert.Same(work.Recipes, first.ServiceProvider.GetRequiredService<IRecipeRepository>());
        Assert.Same(work.Users, first.ServiceProvider.GetRequiredService<IUserRepository>());
        Assert.Same(work, first.ServiceProvider.GetRequiredService<IUnitOfWork>());
        Assert.NotSame(work, second.ServiceProvider.GetRequiredService<IUnitOfWork>());
    }

    private static async Task Csrf(HttpClient client)
    {
        var token = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", token.GetProperty("token").GetString());
    }
    private static async Task Login(HttpClient client)
    {
        await Csrf(client);
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = "demo@recipebook.local", password = "RecipeBook123!" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await Csrf(client);
    }

    [Fact]
    public async Task Public_reads_and_protected_writes_have_correct_contracts()
    {
        using var host = new TestHost(); using var client = host.CreateClient();
        var recipes = await client.GetFromJsonAsync<JsonElement>("/api/recipes");
        Assert.True(recipes.GetArrayLength() >= 3);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/recipes", RecipeTests.Valid)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/recipes/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/about")).StatusCode);
    }

    [Fact]
    public async Task Login_crud_validation_and_logout_work_over_http()
    {
        using var host = new TestHost(); using var client = host.CreateClient();
        await Login(client);
        var created = await client.PostAsJsonAsync("/api/recipes", RecipeTests.Valid);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var location = created.Headers.Location!;
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(location)).StatusCode);
        var invalid = await client.PutAsJsonAsync(location, RecipeTests.Valid with { PrepMinutes = 0 });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Contains("Preparation time", await invalid.Content.ReadAsStringAsync());
        var updated = await client.PutAsJsonAsync(location, RecipeTests.Valid with { Title = "Edited pasta" });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Contains("Edited pasta", await (await client.GetAsync(location)).Content.ReadAsStringAsync());
        var search = await client.GetFromJsonAsync<JsonElement>("/api/recipes?search=EDITED&category=Dinner");
        Assert.Equal(1, search.GetArrayLength());
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(location)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(location)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Registration_is_persistent_unique_and_cannot_edit_others()
    {
        using var host = new TestHost(); using var client = host.CreateClient();
        await Csrf(client);
        var input = new { name = "New cook", email = " COOK@example.com ", password = "LongPassword123!" };
        var registration = await client.PostAsJsonAsync("/api/auth/register", input);
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        Assert.DoesNotContain("password", (await registration.Content.ReadAsStringAsync()).ToLowerInvariant());
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/auth/register", input)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/register", new { name = "X", email = "bad", password = "short" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", new { email = input.email, password = "wrong" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", input)).StatusCode);
        await Csrf(client);
        Assert.Contains("cook@example.com", await (await client.GetAsync("/api/auth/me")).Content.ReadAsStringAsync());
        var recipes = await client.GetFromJsonAsync<JsonElement>("/api/recipes");
        var id = recipes[0].GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"/api/recipes/{id}", RecipeTests.Valid)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync($"/api/recipes/{id}")).StatusCode);
    }

    [Fact]
    public async Task Unsafe_requests_require_antiforgery_token()
    {
        using var host = new TestHost(); using var client = host.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/login", new { email = "demo@recipebook.local", password = "RecipeBook123!" })).StatusCode);
        await Login(client);
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/recipes", RecipeTests.Valid)).StatusCode);
    }
}

