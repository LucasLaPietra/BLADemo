using RecipeBook.Domain;

namespace RecipeBook.Application;

public sealed class RecipeService(IUnitOfWork unitOfWork)
{
    private IRecipeRepository Repository => unitOfWork.Recipes;
    public Task<IReadOnlyList<Recipe>> List(string? search, string? category) => Repository.List(search?.Trim(), category);
    public async Task<Recipe> Get(Guid id) => await Repository.Get(id) ?? throw new MissingException();
    public async Task<Recipe> Create(Guid owner, RecipeInput input)
    {
        var recipe = Recipe.Create(owner, input);
        await Repository.Add(recipe);
        await unitOfWork.SaveChangesAsync();
        return recipe;
    }
    public async Task<Recipe> Update(Guid id, Guid owner, RecipeInput input)
    {
        var recipe = await Owned(id, owner);
        recipe.Update(input);
        await unitOfWork.SaveChangesAsync();
        return recipe;
    }
    public async Task Delete(Guid id, Guid owner)
    {
        await Repository.Delete(await Owned(id, owner));
        await unitOfWork.SaveChangesAsync();
    }
    private async Task<Recipe> Owned(Guid id, Guid owner)
    {
        var recipe = await Get(id);
        if (recipe.OwnerId != owner) throw new ForbiddenException();
        return recipe;
    }
}
