using System.Net.Mail;

namespace RecipeBook.Domain;

public sealed class User
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string PasswordHash { get; private set; } = "";
    private User() { }
    public static string NormalizeEmail(string email) => (email ?? "").Trim().ToLowerInvariant();
    public static User Create(string name, string email, string passwordHash)
    {
        email = NormalizeEmail(email);
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 80) throw new RuleException("Name is required (at most 80 characters).");
        if (email.Length > 254 || !MailAddress.TryCreate(email, out var address) || address.Address != email)
            throw new RuleException("Enter a valid email address.");
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new RuleException("A password hash is required.");
        return new User { Id = Guid.NewGuid(), Name = name.Trim(), Email = email, PasswordHash = passwordHash };
    }
}
