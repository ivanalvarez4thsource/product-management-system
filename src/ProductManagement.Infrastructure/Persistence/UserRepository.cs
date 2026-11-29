using Microsoft.Data.SqlClient;
using ProductManagement.Application.Abstractions;
using ProductManagement.Domain.Entities;

namespace ProductManagement.Infrastructure.Persistence;

public sealed class UserRepository : IUserRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public UserRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public async Task<bool> ExistsByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.Users WHERE Email = @Email) THEN 1 ELSE 0 END;";
        command.Parameters.Add(new SqlParameter("@Email", System.Data.SqlDbType.NVarChar, 320)
        {
            Value = email.Trim().ToLowerInvariant()
        });

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is 1;
    }

    public async Task<User?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT Id, Name, Email, PasswordHash, CreatedAt
FROM dbo.Users
WHERE Email = @Email;";
        command.Parameters.Add(new SqlParameter("@Email", System.Data.SqlDbType.NVarChar, 320)
        {
            Value = email.Trim().ToLowerInvariant()
        });

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var id = reader.GetGuid(reader.GetOrdinal("Id"));
        var name = reader.GetString(reader.GetOrdinal("Name"));
        var normalizedEmail = reader.GetString(reader.GetOrdinal("Email"));
        var passwordHash = reader.GetString(reader.GetOrdinal("PasswordHash"));
        var createdAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"));

        return new User(id, name, normalizedEmail, passwordHash, createdAt);
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO dbo.Users (Id, Name, Email, PasswordHash, CreatedAt)
VALUES (@Id, @Name, @Email, @PasswordHash, @CreatedAt);";
        command.Parameters.AddWithValue("@Id", user.Id);
        command.Parameters.Add(new SqlParameter("@Name", System.Data.SqlDbType.NVarChar, 200) { Value = user.Name });
        command.Parameters.Add(new SqlParameter("@Email", System.Data.SqlDbType.NVarChar, 320) { Value = user.Email });
        command.Parameters.Add(new SqlParameter("@PasswordHash", System.Data.SqlDbType.NVarChar, 512) { Value = user.PasswordHash });
        command.Parameters.Add(new SqlParameter("@CreatedAt", System.Data.SqlDbType.DateTime2) { Value = user.CreatedAt });

        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (SqlException exception) when (exception.Number == 2601 || exception.Number == 2627)
        {
            throw new InvalidOperationException("A user with this email address is already registered.", exception);
        }
    }
}
