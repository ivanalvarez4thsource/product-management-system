using Moq;
using ProductManagement.Application.Abstractions;
using ProductManagement.Application.DTOs;
using ProductManagement.Application.Exceptions;
using ProductManagement.Application.Services;
using ProductManagement.Domain.Entities;

namespace ProductManagement.Application.UnitTests.Services;

public class AuthenticationServiceTests
{
    private const string ValidName = "Ada Lovelace";
    private const string ValidEmail = "ada@example.com";
    private const string ValidPassword = "long-password";
    private const string PasswordHash = "hashed-password";
    private const string AccessToken = "signed-access-token";

    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly Mock<ITokenService> _tokenService = new();

    public AuthenticationServiceTests()
    {
        _userRepository
            .Setup(repository => repository.ExistsByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _passwordHasher
            .Setup(hasher => hasher.HashPassword(It.IsAny<string>()))
            .Returns(PasswordHash);
        _passwordHasher
            .Setup(hasher => hasher.VerifyPassword(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(true);
        _tokenService
            .Setup(service => service.GenerateAccessToken(It.IsAny<User>()))
            .Returns((AccessToken, DateTime.UtcNow.AddMinutes(60)));
    }

    [Fact]
    public async Task RegisterAsync_creates_user_and_returns_registration_response()
    {
        RegisterResponse response = await CreateSut().RegisterAsync(
            new RegisterRequest(ValidName, ValidEmail, ValidPassword));

        Assert.Equal(ValidName, response.Name);
        Assert.Equal(ValidEmail, response.Email);
        Assert.NotEqual(Guid.Empty, response.UserId);
        _passwordHasher.Verify(hasher => hasher.HashPassword(ValidPassword), Times.Once);
        _userRepository.Verify(repository => repository.AddAsync(
            It.Is<User>(user => user.Name == ValidName && user.Email == ValidEmail && user.PasswordHash == PasswordHash),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_rejects_duplicate_email()
    {
        _userRepository
            .Setup(repository => repository.ExistsByEmailAsync(ValidEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateSut().RegisterAsync(
            new RegisterRequest(ValidName, ValidEmail, ValidPassword)));

        _userRepository.Verify(repository => repository.AddAsync(
            It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    public static IEnumerable<object[]> InvalidRegistrationRequests =>
    [
        [new RegisterRequest(ValidName, "invalid-email", ValidPassword)],
        [new RegisterRequest("", ValidEmail, ValidPassword)],
        [new RegisterRequest(ValidName, ValidEmail, "short7!")]
    ];

    [Theory]
    [MemberData(nameof(InvalidRegistrationRequests))]
    public async Task RegisterAsync_rejects_invalid_request_without_persisting(RegisterRequest request)
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() => CreateSut().RegisterAsync(request));

        _userRepository.Verify(repository => repository.AddAsync(
            It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_hashes_password_before_persisting_user()
    {
        var operationOrder = new List<string>();
        _passwordHasher
            .Setup(hasher => hasher.HashPassword(ValidPassword))
            .Callback(() => operationOrder.Add("hash"))
            .Returns(PasswordHash);
        _userRepository
            .Setup(repository => repository.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((_, _) => operationOrder.Add("persist"))
            .Returns(Task.CompletedTask);

        await CreateSut().RegisterAsync(new RegisterRequest(ValidName, ValidEmail, ValidPassword));

        Assert.Equal(["hash", "persist"], operationOrder);
    }

    [Fact]
    public async Task RegisterAsync_response_does_not_expose_password_hash()
    {
        RegisterResponse response = await CreateSut().RegisterAsync(
            new RegisterRequest(ValidName, ValidEmail, ValidPassword));

        Assert.Null(typeof(RegisterResponse).GetProperty(nameof(User.PasswordHash)));
        Assert.DoesNotContain("PasswordHash", response.GetType().GetProperties().Select(property => property.Name));
    }

    [Fact]
    public async Task LoginAsync_valid_credentials_returns_access_token()
    {
        _userRepository
            .Setup(repository => repository.ExistsByEmailAsync(ValidEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _userRepository
            .Setup(repository => repository.GetByEmailAsync(ValidEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User(ValidName, ValidEmail, PasswordHash));

        var response = await CreateSut().LoginAsync(new LoginRequest(ValidEmail, ValidPassword));

        Assert.Equal(ValidName, response.Name);
        Assert.Equal(ValidEmail, response.Email);
        Assert.Equal(AccessToken, response.AccessToken);
        Assert.True(response.ExpiresAt > DateTime.UtcNow);
        _passwordHasher.Verify(
            hasher => hasher.VerifyPassword(ValidPassword, PasswordHash),
            Times.Once);
        _tokenService.Verify(
            service => service.GenerateAccessToken(It.Is<User>(user => user.Email == ValidEmail)),
            Times.Once);
    }

    [Fact]
    public async Task LoginAsync_invalid_email_format_throws_argument_exception()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => CreateSut().LoginAsync(
            new LoginRequest("invalid-email", ValidPassword)));
    }

    [Fact]
    public async Task LoginAsync_unknown_email_throws_generic_invalid_credentials()
    {
        _userRepository
            .Setup(repository => repository.GetByEmailAsync(ValidEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => CreateSut().LoginAsync(
            new LoginRequest(ValidEmail, ValidPassword)));

        _passwordHasher.Verify(
            hasher => hasher.VerifyPassword(It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
        _tokenService.Verify(
            service => service.GenerateAccessToken(It.IsAny<User>()),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_invalid_password_throws_generic_invalid_credentials()
    {
        _userRepository
            .Setup(repository => repository.GetByEmailAsync(ValidEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User(ValidName, ValidEmail, PasswordHash));
        _passwordHasher
            .Setup(hasher => hasher.VerifyPassword(ValidPassword, PasswordHash))
            .Returns(false);

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => CreateSut().LoginAsync(
            new LoginRequest(ValidEmail, ValidPassword)));

        _tokenService.Verify(
            service => service.GenerateAccessToken(It.IsAny<User>()),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_normalizes_email_before_lookup()
    {
        _userRepository
            .Setup(repository => repository.GetByEmailAsync(ValidEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User(ValidName, ValidEmail, PasswordHash));

        await CreateSut().LoginAsync(new LoginRequest("  ADA@EXAMPLE.COM  ", ValidPassword));

        _userRepository.Verify(
            repository => repository.GetByEmailAsync(ValidEmail, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task LoginAsync_rejects_empty_access_token()
    {
        _userRepository
            .Setup(repository => repository.GetByEmailAsync(ValidEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User(ValidName, ValidEmail, PasswordHash));
        _tokenService
            .Setup(service => service.GenerateAccessToken(It.IsAny<User>()))
            .Returns((string.Empty, DateTime.UtcNow.AddMinutes(60)));

        await Assert.ThrowsAsync<TokenGenerationException>(() => CreateSut().LoginAsync(
            new LoginRequest(ValidEmail, ValidPassword)));
    }

    [Fact]
    public async Task LoginAsync_rejects_expired_access_token()
    {
        _userRepository
            .Setup(repository => repository.GetByEmailAsync(ValidEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User(ValidName, ValidEmail, PasswordHash));
        _tokenService
            .Setup(service => service.GenerateAccessToken(It.IsAny<User>()))
            .Returns(("expired-token", DateTime.UtcNow.AddSeconds(-1)));

        await Assert.ThrowsAsync<TokenGenerationException>(() => CreateSut().LoginAsync(
            new LoginRequest(ValidEmail, ValidPassword)));
    }

    [Fact]
    public async Task LoginAsync_propagates_token_generation_failure()
    {
        _userRepository
            .Setup(repository => repository.GetByEmailAsync(ValidEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User(ValidName, ValidEmail, PasswordHash));
        _tokenService
            .Setup(service => service.GenerateAccessToken(It.IsAny<User>()))
            .Throws(new InvalidOperationException("Token signing failed."));

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateSut().LoginAsync(
            new LoginRequest(ValidEmail, ValidPassword)));
    }

    private AuthenticationService CreateSut() => new(_userRepository.Object, _passwordHasher.Object, _tokenService.Object);
}
