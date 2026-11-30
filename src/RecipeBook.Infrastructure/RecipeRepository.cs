using Microsoft.EntityFrameworkCore;
using RecipeBook.Application;
using RecipeBook.Domain;

namespace RecipeBook.Infrastructure;

public sealed class RecipeRepository(RecipeDbContext db) : IRecipeRepository
{
    public async Task<IReadOnlyList<Recipe>> List(string? search, string? category)
    {
        var query = db.Recipes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLowerInvariant();
            query = query.Where(r => r.Title.ToLower().Contains(term) || r.Ingredients.ToLower().Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(r => r.Category == category);
        return await query.OrderByDescending(r => r.CreatedAt).ThenBy(r => r.Id).ToListAsync();
    }

    public Task<Recipe?> Get(Guid id) => db.Recipes.SingleOrDefaultAsync(r => r.Id == id);

    public Task Add(Recipe recipe)
    {
        db.Recipes.Add(recipe);
        return Task.CompletedTask;
    }

    public Task Delete(Recipe recipe)
    {
        db.Recipes.Remove(recipe);
        return Task.CompletedTask;
    }
}
