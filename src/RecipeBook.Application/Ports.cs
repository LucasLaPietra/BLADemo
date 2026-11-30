using RecipeBook.Domain;

namespace RecipeBook.Application;

public interface IRecipeRepository
{
    Task<IReadOnlyList<Recipe>> List(string? search, string? category);
    Task<Recipe?> Get(Guid id);
    Task Add(Recipe recipe);
    Task Delete(Recipe recipe);
}
public interface IUserRepository
{
    Task<User?> FindByEmail(string email);
    Task<User?> Get(Guid id);
    Task Add(User user);
}
/// <summary>Stages changes through repositories and commits them as one atomic operation.</summary>
public interface IUnitOfWork
{
    IRecipeRepository Recipes { get; }
    IUserRepository Users { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
public interface IPasswordService
{
    string Hash(string password);
    bool Verify(string hash, string password);
}
public class MissingException() : Exception("Recipe not found.");
public class ForbiddenException() : Exception("Only the recipe owner can change it.");
public class ConflictException() : Exception("An account with that email already exists.");
public class CredentialsException() : Exception("Email or password is incorrect.");
