using RecipeBook.Domain;

namespace RecipeBook.Application;

public record RegisterInput(string Name, string Email, string Password);
public record LoginInput(string Email, string Password);
public record UserView(Guid Id, string Name, string Email)
{
    public static UserView From(User user) => new(user.Id, user.Name, user.Email);
}
public sealed class AuthService(IUnitOfWork unitOfWork, IPasswordService passwords)
{
    private IUserRepository Users => unitOfWork.Users;
    public async Task<UserView> Register(RegisterInput input)
    {
        if (string.IsNullOrEmpty(input.Password) || input.Password.Length is < 10 or > 128)
            throw new RuleException("Use a password between 10 and 128 characters.");
        var user = User.Create(input.Name, input.Email, passwords.Hash(input.Password));
        if (await Users.FindByEmail(user.Email) is not null) throw new ConflictException();
        await Users.Add(user);
        await unitOfWork.SaveChangesAsync();
        return UserView.From(user);
    }
    public async Task<UserView> Login(LoginInput input)
    {
        if (string.IsNullOrEmpty(input.Password) || input.Password.Length > 128) throw new CredentialsException();
        var user = await Users.FindByEmail(User.NormalizeEmail(input.Email));
        if (user is null || !passwords.Verify(user.PasswordHash, input.Password)) throw new CredentialsException();
        return UserView.From(user);
    }
    public async Task<UserView> Me(Guid id) => UserView.From(await Users.Get(id) ?? throw new CredentialsException());
}
