using System.Net.Mail;

namespace ProductManagement.Domain.Entities;

public class User
{
    public Guid Id { get; }

    public string Name { get; }

    public string Email { get; }

    public string PasswordHash { get; }

    public DateTime CreatedAt { get; }

    public User(string name, string email, string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        if (!MailAddress.TryCreate(email, out var mailAddress) ||
            !string.Equals(mailAddress.Address, email, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("A valid email address is required.", nameof(email));
        }

        Id = Guid.NewGuid();
        Name = name;
        Email = email;
        PasswordHash = passwordHash;
        CreatedAt = DateTime.UtcNow;
    }
}
