using RecipeBook.Application;

namespace RecipeBook.Tests;

internal sealed class TestUnitOfWork(IRecipeRepository? recipes = null, IUserRepository? users = null) : IUnitOfWork
{
    public IRecipeRepository Recipes => recipes ?? throw new InvalidOperationException("Recipe repository not configured in this test.");
    public IUserRepository Users => users ?? throw new InvalidOperationException("User repository not configured in this test.");
    public int Commits { get; private set; }
    public Exception? CommitFailure { get; set; }
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (CommitFailure is not null) return Task.FromException<int>(CommitFailure);
        Commits++;
        return Task.FromResult(1);
    }
}
