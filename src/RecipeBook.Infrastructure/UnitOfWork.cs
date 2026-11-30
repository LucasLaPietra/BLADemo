using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RecipeBook.Application;
using RecipeBook.Domain;

namespace RecipeBook.Infrastructure;

/// <summary>
/// Both repositories share this scoped context. EF Core commits all pending changes in
/// one transaction. The DI scope owns disposal; abandoning a scope never commits changes.
/// </summary>
public sealed class UnitOfWork(RecipeDbContext db, ILogger<UnitOfWork> logger) : IUnitOfWork
{
    public IRecipeRepository Recipes { get; } = new RecipeRepository(db);
    public IUserRepository Users { get; } = new UserRepository(db);

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var affected = await db.SaveChangesAsync(cancellationToken);
            logger.LogDebug("Unit of work committed {AffectedEntries} entries", affected);
            return affected;
        }
        catch (DbUpdateException error) when (
            error.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 } &&
            error.Entries.Any(entry => entry.Entity is User))
        {
            // Discard the entire failed batch, not just the conflicting user.
            db.ChangeTracker.Clear();
            logger.LogWarning("Unit of work rejected a duplicate user email");
            throw new ConflictException();
        }
        catch (DbUpdateException error)
        {
            db.ChangeTracker.Clear();
            // Do not include database exception messages or entity values in logs.
            logger.LogError("Unit of work failed with {ErrorType}; pending changes discarded", error.GetType().Name);
            throw;
        }
    }
}
