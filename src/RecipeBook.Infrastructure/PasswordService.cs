using Microsoft.AspNetCore.Identity;
using RecipeBook.Application;

namespace RecipeBook.Infrastructure;

public sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<object> hasher = new();
    private readonly object context = new();
    public string Hash(string password) => hasher.HashPassword(context, password);
    public bool Verify(string hash, string password) => hasher.VerifyHashedPassword(context, hash, password) != PasswordVerificationResult.Failed;
}
