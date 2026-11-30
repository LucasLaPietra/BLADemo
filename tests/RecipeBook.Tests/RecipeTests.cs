using RecipeBook.Domain;
using RecipeBook.Application;

namespace RecipeBook.Tests;

public class RecipeTests
{
    public static RecipeInput Valid => new("Lemon pasta", "A bright weeknight dinner", "Pasta\nLemon", "Boil pasta. Toss with lemon.", "Dinner", 20, 2);

    [Fact]
    public void Create_trims_title_and_assigns_identity()
    {
        var owner = Guid.NewGuid();
        var recipe = Recipe.Create(owner, Valid with { Title = "  Lemon pasta  " });
        Assert.NotEqual(Guid.Empty, recipe.Id);
        Assert.Equal(owner, recipe.OwnerId);
        Assert.Equal("Lemon pasta", recipe.Title);
    }

    [Theory]
    [InlineData("", 20, 2)]
    [InlineData("Dinner", 0, 2)]
    [InlineData("Dinner", 1441, 2)]
    [InlineData("Dinner", 20, 0)]
    [InlineData("Dinner", 20, 101)]
    public void Invalid_recipe_is_rejected(string title, int minutes, int servings) =>
        Assert.Throws<RuleException>(() => Recipe.Create(Guid.NewGuid(), Valid with { Title = title, PrepMinutes = minutes, Servings = servings }));

    [Fact]
    public void Invalid_update_does_not_partially_modify_recipe()
    {
        var recipe = Recipe.Create(Guid.NewGuid(), Valid);
        Assert.Throws<RuleException>(() => recipe.Update(Valid with { Title = "Changed", Ingredients = "" }));
        Assert.Equal(Valid.Title, recipe.Title);
    }

    [Fact]
    public async Task Service_enforces_ownership_and_missing_records()
    {
        var repository = new MemoryRecipes();
        var unitOfWork = new TestUnitOfWork(repository);
        var service = new RecipeService(unitOfWork);
        var owner = Guid.NewGuid();
        var recipe = await service.Create(owner, Valid);
        Assert.Equal(1, unitOfWork.Commits);
        await Assert.ThrowsAsync<ForbiddenException>(() => service.Update(recipe.Id, Guid.NewGuid(), Valid));
        await Assert.ThrowsAsync<ForbiddenException>(() => service.Delete(recipe.Id, Guid.NewGuid()));
        await Assert.ThrowsAsync<MissingException>(() => service.Get(Guid.NewGuid()));
        await Assert.ThrowsAsync<RuleException>(() => service.Update(recipe.Id, owner, Valid with { Title = "" }));
        Assert.Equal(1, unitOfWork.Commits);
        await service.Update(recipe.Id, owner, Valid with { Title = "New title" });
        Assert.Equal("New title", (await service.Get(recipe.Id)).Title);
        await service.Delete(recipe.Id, owner);
        Assert.Empty(await service.List(null, null));
        Assert.Equal(3, unitOfWork.Commits);
    }

    [Fact]
    public async Task Service_propagates_commit_failures()
    {
        var unitOfWork = new TestUnitOfWork(new MemoryRecipes()) { CommitFailure = new InvalidOperationException("Database unavailable") };
        await Assert.ThrowsAsync<InvalidOperationException>(() => new RecipeService(unitOfWork).Create(Guid.NewGuid(), Valid));
        Assert.Equal(0, unitOfWork.Commits);
    }

    private sealed class MemoryRecipes : IRecipeRepository
    {
        private readonly List<Recipe> items = [];
        public Task<IReadOnlyList<Recipe>> List(string? search, string? category) => Task.FromResult<IReadOnlyList<Recipe>>(items.ToList());
        public Task<Recipe?> Get(Guid id) => Task.FromResult(items.SingleOrDefault(r => r.Id == id));
        public Task Add(Recipe recipe) { items.Add(recipe); return Task.CompletedTask; }
        public Task Delete(Recipe recipe) { items.Remove(recipe); return Task.CompletedTask; }
    }
}
