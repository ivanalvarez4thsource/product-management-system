using ProductManagement.Application.Abstractions;
using ProductManagement.Application.DTOs;

namespace ProductManagement.Application.Services;

public sealed class AuthenticationService(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher)
{
    public Task<RegisterResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("User registration is not implemented yet.");
    }
}
