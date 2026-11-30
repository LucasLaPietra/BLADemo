using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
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
    public async Task Add(Recipe recipe) { db.Recipes.Add(recipe); await db.SaveChangesAsync(); }
    public async Task Save() => await db.SaveChangesAsync();
    public async Task Delete(Recipe recipe) { db.Recipes.Remove(recipe); await db.SaveChangesAsync(); }
}
public sealed class UserRepository(RecipeDbContext db) : IUserRepository
{
    public Task<User?> FindByEmail(string email) => db.Users.SingleOrDefaultAsync(u => u.Email == email);
    public Task<User?> Get(Guid id) => db.Users.SingleOrDefaultAsync(u => u.Id == id);
    public async Task Add(User user)
    {
        db.Users.Add(user);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            db.Entry(user).State = EntityState.Detached;
            throw new ConflictException();
        }
    }
}
public sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<object> hasher = new();
    private readonly object context = new();
    public string Hash(string password) => hasher.HashPassword(context, password);
    public bool Verify(string hash, string password) => hasher.VerifyHashedPassword(context, hash, password) != PasswordVerificationResult.Failed;
}
