using ProductManagement.Domain.Entities;

namespace ProductManagement.Application.Abstractions;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) GenerateAccessToken(User user);
}
