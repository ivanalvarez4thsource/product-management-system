namespace ProductManagement.Application.DTOs;

public sealed record LoginResponse(
    Guid UserId,
    string Name,
    string Email,
    string AccessToken,
    DateTime ExpiresAt);
