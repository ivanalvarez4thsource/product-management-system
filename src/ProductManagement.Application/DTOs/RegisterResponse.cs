namespace ProductManagement.Application.DTOs;

public sealed record RegisterResponse(Guid UserId, string Name, string Email, DateTime CreatedAt);
