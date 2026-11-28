using System.Net.Mail;
using ProductManagement.Application.Abstractions;
using ProductManagement.Application.DTOs;
using ProductManagement.Domain.Entities;

namespace ProductManagement.Application.Services;

public sealed class AuthenticationService
{
    private const int MinimumPasswordLength = 8;

    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public AuthenticationService(IUserRepository userRepository, IPasswordHasher passwordHasher)
    {
        ArgumentNullException.ThrowIfNull(userRepository);
        ArgumentNullException.ThrowIfNull(passwordHasher);

        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<RegisterResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Email);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Password);

        var name = request.Name.Trim();
        var email = request.Email.Trim();

        if (!MailAddress.TryCreate(email, out var mailAddress) ||
            !string.Equals(mailAddress.Address, email, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("A valid email address is required.", nameof(request));
        }

        var normalizedEmail = email.ToLowerInvariant();

        if (request.Password.Length < MinimumPasswordLength)
        {
            throw new ArgumentException(
                $"Password must be at least {MinimumPasswordLength} characters long.",
                nameof(request));
        }

        if (await _userRepository.ExistsByEmailAsync(normalizedEmail, cancellationToken))
        {
            throw new InvalidOperationException("A user with this email address is already registered.");
        }

        var passwordHash = _passwordHasher.HashPassword(request.Password);
        var user = new User(name, normalizedEmail, passwordHash);

        await _userRepository.AddAsync(user, cancellationToken);

        return new RegisterResponse(user.Id, user.Name, user.Email, user.CreatedAt);
    }
}
