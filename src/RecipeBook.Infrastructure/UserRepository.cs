using Microsoft.EntityFrameworkCore;
using RecipeBook.Application;
using RecipeBook.Domain;

namespace RecipeBook.Infrastructure;

public sealed class UserRepository(RecipeDbContext db) : IUserRepository
{
    public Task<User?> FindByEmail(string email) => db.Users.SingleOrDefaultAsync(u => u.Email == email);
    public Task<User?> Get(Guid id) => db.Users.SingleOrDefaultAsync(u => u.Id == id);

    public Task Add(User user)
    {
        db.Users.Add(user);
        return Task.CompletedTask;
    }
}
