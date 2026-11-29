using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ProductManagement.Application.Abstractions;
using ProductManagement.Domain.Entities;

namespace ProductManagement.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public string SigningKey { get; init; } = string.Empty;
    public int ExpirationMinutes { get; init; } = 60;
}

public sealed class JwtTokenService : ITokenService
{
    private readonly JwtOptions _options;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value;

        ArgumentException.ThrowIfNullOrWhiteSpace(_options.Issuer);
        ArgumentException.ThrowIfNullOrWhiteSpace(_options.Audience);
        ArgumentException.ThrowIfNullOrWhiteSpace(_options.SigningKey);

        if (_options.ExpirationMinutes <= 0)
        {
            throw new ArgumentException("JWT expiration must be greater than zero.", nameof(options));
        }
    }

    public (string Token, DateTime ExpiresAt) GenerateAccessToken(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var expiresAt = DateTime.UtcNow.AddMinutes(_options.ExpirationMinutes);
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)),
            SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Name, user.Name),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt,
            signingCredentials: credentials);

        var encodedToken = new JwtSecurityTokenHandler().WriteToken(token);

        if (string.IsNullOrWhiteSpace(encodedToken))
        {
            throw new InvalidOperationException("JWT token generation produced an empty token.");
        }

        if (expiresAt <= DateTime.UtcNow)
        {
            throw new InvalidOperationException("JWT token generation produced an invalid expiration.");
        }

        return (encodedToken, expiresAt);
    }
}
