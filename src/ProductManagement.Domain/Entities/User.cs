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
        : this(Guid.NewGuid(), name, email, passwordHash, DateTime.UtcNow)
    {
    }

    public User(Guid id, string name, string email, string passwordHash, DateTime createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        if (id == Guid.Empty)
        {
            throw new ArgumentException("A user identifier is required.", nameof(id));
        }

        if (!MailAddress.TryCreate(email, out var mailAddress) ||
            !string.Equals(mailAddress.Address, email, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("A valid email address is required.", nameof(email));
        }

        Id = id;
        Name = name;
        Email = email;
        PasswordHash = passwordHash;
        CreatedAt = createdAt.Kind == DateTimeKind.Utc
            ? createdAt
            : createdAt.ToUniversalTime();
    }
}
