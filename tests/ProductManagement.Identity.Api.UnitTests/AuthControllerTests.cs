using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ProductManagement.Application.Abstractions;
using ProductManagement.Application.DTOs;
using ProductManagement.Application.Services;
using ProductManagement.Domain.Entities;
using ProductManagement.Identity.Api.Controllers;

namespace ProductManagement.Identity.Api.UnitTests;

public sealed class AuthControllerTests
{
    [Fact]
    public async Task register_returns_201_with_registration_response()
    {
        var service = CreateService(out var repository, out var hasher, out var tokens);
        var controller = new AuthController(service);

        var result = await controller.Register(
            new RegisterRequest("Ada Lovelace", "ada@example.com", "long-password"),
            CancellationToken.None);

        var created = Assert.IsType<CreatedResult>(result.Result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        Assert.IsType<RegisterResponse>(created.Value);
        repository.Verify(repository => repository.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task login_returns_200_with_login_response()
    {
        var service = CreateService(out var repository, out var hasher, out var tokens);
        repository
            .Setup(repository => repository.GetByEmailAsync("ada@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User("Ada Lovelace", "ada@example.com", "hashed-password"));
        hasher.Setup(hasher => hasher.VerifyPassword("long-password", "hashed-password")).Returns(true);
        tokens.Setup(tokens => tokens.GenerateAccessToken(It.IsAny<User>()))
            .Returns(("test-token", DateTime.UtcNow.AddMinutes(60)));
        var controller = new AuthController(service);

        var result = await controller.Login(
            new LoginRequest("ada@example.com", "long-password"),
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
        Assert.IsType<LoginResponse>(ok.Value);
    }

    [Fact]
    public async Task login_returns_401_for_invalid_credentials()
    {
        var service = CreateService(out var repository, out _, out _);
        repository
            .Setup(repository => repository.GetByEmailAsync("ada@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        var controller = new AuthController(service);

        var result = await controller.Login(
            new LoginRequest("ada@example.com", "long-password"),
            CancellationToken.None);

        var problem = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status401Unauthorized, problem.StatusCode);
    }

    [Fact]
    public void public_returns_200()
    {
        var controller = new AuthController(CreateService(out _, out _, out _));

        var result = controller.Public();

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public void me_returns_authenticated_user_claims()
    {
        var controller = new AuthController(CreateService(out _, out _, out _));
        var userId = Guid.NewGuid();
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([
                    new Claim("sub", userId.ToString()),
                    new Claim("name", "Ada Lovelace"),
                    new Claim("email", "ada@example.com")
                ], "Test"))
            }
        };

        var result = controller.Me();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<AuthenticatedUserResponse>(ok.Value);
        Assert.Equal(userId, response.UserId);
        Assert.Equal("Ada Lovelace", response.Name);
        Assert.Equal("ada@example.com", response.Email);
    }

    [Fact]
    public async Task login_does_not_return_200_when_token_generation_fails()
    {
        var service = CreateService(out var repository, out var hasher, out var tokens);
        repository
            .Setup(repository => repository.GetByEmailAsync("ada@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User("Ada Lovelace", "ada@example.com", "hashed-password"));
        hasher.Setup(hasher => hasher.VerifyPassword("long-password", "hashed-password")).Returns(true);
        tokens.Setup(tokens => tokens.GenerateAccessToken(It.IsAny<User>()))
            .Throws(new InvalidOperationException("Signing failed."));
        var controller = new AuthController(service);

        await Assert.ThrowsAsync<InvalidOperationException>(() => controller.Login(
            new LoginRequest("ada@example.com", "long-password"),
            CancellationToken.None));
    }

    private static AuthenticationService CreateService(
        out Mock<IUserRepository> repository,
        out Mock<IPasswordHasher> hasher,
        out Mock<ITokenService> tokens)
    {
        repository = new Mock<IUserRepository>();
        hasher = new Mock<IPasswordHasher>();
        tokens = new Mock<ITokenService>();

        repository
            .Setup(repository => repository.ExistsByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        hasher
            .Setup(hasher => hasher.HashPassword(It.IsAny<string>()))
            .Returns("hashed-password");

        return new AuthenticationService(repository.Object, hasher.Object, tokens.Object);
    }
}
