using Microsoft.Data.SqlClient;
using ProductManagement.Domain.Entities;
using ProductManagement.Infrastructure.Persistence;
using ProductManagement.Infrastructure.Security;

namespace ProductManagement.Infrastructure.IntegrationTests;

public sealed class InfrastructureTests
{
    [Fact]
    public async Task user_is_persisted_and_retrieved()
    {
        await using var scope = await CreateTestDatabaseScopeAsync();
        var user = await AddUserAsync(scope, $"persist-{Guid.NewGuid():N}@example.com");

        var retrieved = await scope.Repository.GetByEmailAsync(user.Email);

        Assert.NotNull(retrieved);
        Assert.Equal(user.Id, retrieved.Id);
        Assert.Equal(user.Name, retrieved.Name);
        Assert.Equal(user.Email, retrieved.Email);
        Assert.Equal(user.PasswordHash, retrieved.PasswordHash);
    }

    [Fact]
    public async Task duplicate_email_is_rejected()
    {
        await using var scope = await CreateTestDatabaseScopeAsync();
        var email = $"duplicate-{Guid.NewGuid():N}@example.com";
        await AddUserAsync(scope, email);

        var duplicate = new User("Duplicate User", email, "another-hash");

        await Assert.ThrowsAsync<InvalidOperationException>(() => scope.Repository.AddAsync(duplicate));
    }

    [Fact]
    public async Task password_hasher_verifies_correct_password_and_rejects_incorrect_password()
    {
        var passwordHasher = new MicrosoftPasswordHasher();
        var hash = passwordHasher.HashPassword("Correct-Horse-Battery-Staple!2026");

        Assert.NotEqual("Correct-Horse-Battery-Staple!2026", hash);
        Assert.True(passwordHasher.VerifyPassword("Correct-Horse-Battery-Staple!2026", hash));
        Assert.False(passwordHasher.VerifyPassword("wrong-password", hash));
    }

    private static async Task<TestDatabaseScope> CreateTestDatabaseScopeAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__ProductManagement")
            ?? throw new InvalidOperationException(
                "Set ConnectionStrings__ProductManagement to run Infrastructure integration tests.");

        return new TestDatabaseScope(new SqlConnectionFactory(connectionString), connectionString);
    }

    private static async Task<User> AddUserAsync(TestDatabaseScope scope, string email)
    {
        var hasher = new MicrosoftPasswordHasher();
        var user = new User("Integration Test", email, hasher.HashPassword("Integration-Test-Password!2026"));
        await scope.Repository.AddAsync(user);
        scope.Track(user);
        return user;
    }

    private sealed class TestDatabaseScope : IAsyncDisposable
    {
        private readonly string _connectionString;
        private readonly List<string> _createdEmails = new();

        public TestDatabaseScope(SqlConnectionFactory connectionFactory, string connectionString)
        {
            Repository = new UserRepository(connectionFactory);
            _connectionString = connectionString;
        }

        public UserRepository Repository { get; }

        public void Track(User user) => _createdEmails.Add(user.Email);

        public async ValueTask DisposeAsync()
        {
            if (_createdEmails.Count == 0)
            {
                return;
            }

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM dbo.Users WHERE Email = @Email;";
            var parameter = command.Parameters.Add("@Email", System.Data.SqlDbType.NVarChar, 320);

            foreach (var email in _createdEmails)
            {
                parameter.Value = email;
                await command.ExecuteNonQueryAsync();
            }
        }
    }
}
