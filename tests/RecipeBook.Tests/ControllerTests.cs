using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RecipeBook.Api.Controllers;
using RecipeBook.Application;
using RecipeBook.Domain;
using System.Security.Claims;
using Microsoft.Extensions.Logging.Abstractions;

namespace RecipeBook.Tests;

public class ControllerTests
{
    [Fact]
    public async Task Recipe_controller_translates_use_case_results_to_http_results()
    {
        var repository = new FakeRepository();
        var controller = new RecipesController(new RecipeService(new TestUnitOfWork(repository)), NullLogger<RecipesController>.Instance);
        var owner = Guid.NewGuid();
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext
        { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, owner.ToString())], "test")) } };
        var created = Assert.IsType<CreatedAtActionResult>(await controller.Create(RecipeTests.Valid));
        var recipe = Assert.IsType<Recipe>(created.Value);
        Assert.Equal(owner, recipe.OwnerId);
        Assert.Equal(nameof(RecipesController.Get), created.ActionName);
        Assert.IsType<OkObjectResult>(await controller.Get(recipe.Id));
        Assert.IsType<OkObjectResult>(await controller.List(null, null));
        Assert.IsType<OkObjectResult>(await controller.Update(recipe.Id, RecipeTests.Valid));
        Assert.IsType<NoContentResult>(await controller.Delete(recipe.Id));
        Assert.Null(repository.Stored);
    }
    [Fact]
    public void Mvc_about_returns_a_view() => Assert.IsType<ViewResult>(new HomeController().About());
    private sealed class FakeRepository : IRecipeRepository
    {
        public Recipe? Stored { get; private set; }
        public Task Add(Recipe recipe) { Stored = recipe; return Task.CompletedTask; }
        public Task Delete(Recipe recipe) { Stored = null; return Task.CompletedTask; }
        public Task<Recipe?> Get(Guid id) => Task.FromResult(Stored?.Id == id ? Stored : null);
        public Task<IReadOnlyList<Recipe>> List(string? search, string? category) => Task.FromResult<IReadOnlyList<Recipe>>(Stored is null ? [] : [Stored]);
    }
}
