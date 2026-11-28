using Moq;
using ProductManagement.Application.Abstractions;
using ProductManagement.Application.DTOs;
using ProductManagement.Application.Services;
using ProductManagement.Domain.Entities;

namespace ProductManagement.Application.UnitTests.Services;

public class AuthenticationServiceTests
{
    private const string ValidName = "Ada Lovelace";
    private const string ValidEmail = "ada@example.com";
    private const string ValidPassword = "long-password";
    private const string PasswordHash = "hashed-password";

    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();

    public AuthenticationServiceTests()
    {
        _userRepository
            .Setup(repository => repository.ExistsByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _passwordHasher
            .Setup(hasher => hasher.HashPassword(It.IsAny<string>()))
            .Returns(PasswordHash);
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

    private AuthenticationService CreateSut() => new(_userRepository.Object, _passwordHasher.Object);
}
