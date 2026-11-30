using RecipeBook.Domain;

namespace RecipeBook.Application;

public sealed class RecipeService(IRecipeRepository repository)
{
    public Task<IReadOnlyList<Recipe>> List(string? search, string? category) => repository.List(search?.Trim(), category);
    public async Task<Recipe> Get(Guid id) => await repository.Get(id) ?? throw new MissingException();
    public async Task<Recipe> Create(Guid owner, RecipeInput input)
    {
        var recipe = Recipe.Create(owner, input);
        await repository.Add(recipe);
        return recipe;
    }
    public async Task<Recipe> Update(Guid id, Guid owner, RecipeInput input)
    {
        var recipe = await Owned(id, owner);
        recipe.Update(input);
        await repository.Save();
        return recipe;
    }
    public async Task Delete(Guid id, Guid owner) => await repository.Delete(await Owned(id, owner));
    private async Task<Recipe> Owned(Guid id, Guid owner)
    {
        var recipe = await Get(id);
        if (recipe.OwnerId != owner) throw new ForbiddenException();
        return recipe;
    }
}
