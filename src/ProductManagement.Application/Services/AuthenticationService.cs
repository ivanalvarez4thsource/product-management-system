using System.Net.Mail;
using ProductManagement.Application.Abstractions;
using ProductManagement.Application.DTOs;
using ProductManagement.Application.Exceptions;
using ProductManagement.Domain.Entities;

namespace ProductManagement.Application.Services;

public sealed class AuthenticationService
{
    private const int MinimumPasswordLength = 8;

    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public AuthenticationService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        ArgumentNullException.ThrowIfNull(userRepository);
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ArgumentNullException.ThrowIfNull(tokenService);

        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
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
        var email = NormalizeEmail(request.Email);

        if (request.Password.Length < MinimumPasswordLength)
        {
            throw new ArgumentException(
                $"Password must be at least {MinimumPasswordLength} characters long.",
                nameof(request));
        }

        if (await _userRepository.ExistsByEmailAsync(email, cancellationToken))
        {
            throw new InvalidOperationException("A user with this email address is already registered.");
        }

        var passwordHash = _passwordHasher.HashPassword(request.Password);
        var user = new User(name, email, passwordHash);

        await _userRepository.AddAsync(user, cancellationToken);

        return new RegisterResponse(user.Id, user.Name, user.Email, user.CreatedAt);
    }

    public async Task<LoginResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Email);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Password);

        var email = NormalizeEmail(request.Email);
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);

        if (user is null || !_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            throw new InvalidCredentialsException();
        }

        var (accessToken, expiresAt) = _tokenService.GenerateAccessToken(user);

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            throw new TokenGenerationException();
        }

        if (expiresAt <= DateTime.UtcNow)
        {
            throw new TokenGenerationException();
        }

        return new LoginResponse(user.Id, user.Name, user.Email, accessToken, expiresAt);
    }

    private static string NormalizeEmail(string email)
    {
        var trimmedEmail = email.Trim();

        if (!MailAddress.TryCreate(trimmedEmail, out var mailAddress) ||
            !string.Equals(mailAddress.Address, trimmedEmail, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("A valid email address is required.", nameof(email));
        }

        return trimmedEmail.ToLowerInvariant();
    }
}
