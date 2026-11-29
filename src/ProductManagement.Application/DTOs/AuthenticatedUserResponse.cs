namespace ProductManagement.Application.DTOs;

public sealed record AuthenticatedUserResponse(Guid UserId, string Name, string Email);
