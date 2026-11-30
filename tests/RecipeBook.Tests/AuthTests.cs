using RecipeBook.Application;
using RecipeBook.Domain;
using RecipeBook.Infrastructure;

namespace RecipeBook.Tests;

public class AuthTests
{
    [Fact]
    public async Task Registration_normalizes_email_and_login_verifies_password()
    {
        var users = new MemoryUsers();
        var unitOfWork = new TestUnitOfWork(users: users);
        var service = new AuthService(unitOfWork, new PasswordService());
        var user = await service.Register(new("  Cook  ", " COOK@example.com ", "MyPassword123!"));
        Assert.Equal("Cook", user.Name);
        Assert.Equal("cook@example.com", user.Email);
        Assert.Equal(user, await service.Me(user.Id));
        Assert.Equal(user, await service.Login(new("COOK@example.com", "MyPassword123!")));
        await Assert.ThrowsAsync<ConflictException>(() => service.Register(new("Other", user.Email, "LongPassword123!")));
        await Assert.ThrowsAsync<CredentialsException>(() => service.Login(new(user.Email, "incorrect")));
        await Assert.ThrowsAsync<CredentialsException>(() => service.Login(new("missing@example.com", "incorrect")));
        await Assert.ThrowsAsync<CredentialsException>(() => service.Me(Guid.NewGuid()));
        Assert.Equal(1, unitOfWork.Commits);
    }
    [Theory]
    [InlineData("", "a@b.com", "LongPassword123!")]
    [InlineData("Cook", "invalid", "LongPassword123!")]
    [InlineData("Cook", "a@b.com", "short")]
    public async Task Invalid_registration_does_not_write_user(string name, string email, string password)
    {
        var users = new MemoryUsers();
        var unitOfWork = new TestUnitOfWork(users: users);
        await Assert.ThrowsAsync<RuleException>(() => new AuthService(unitOfWork, new PasswordService()).Register(new(name, email, password)));
        Assert.Null(users.Stored);
        Assert.Equal(0, unitOfWork.Commits);
    }
    private sealed class MemoryUsers : IUserRepository
    {
        public User? Stored { get; private set; }
        public Task Add(User user) { Stored = user; return Task.CompletedTask; }
        public Task<User?> Get(Guid id) => Task.FromResult(Stored?.Id == id ? Stored : null);
        public Task<User?> FindByEmail(string email) => Task.FromResult(Stored?.Email == email ? Stored : null);
    }
}
