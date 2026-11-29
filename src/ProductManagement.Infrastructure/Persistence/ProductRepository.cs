using Microsoft.Data.SqlClient;
using ProductManagement.Application.Abstractions;
using ProductManagement.Domain.Entities;

namespace ProductManagement.Infrastructure.Persistence;

public sealed class ProductRepository : IProductRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public ProductRepository(SqlConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public async Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT Id, Name, Description, Price, Stock, CreatedAt
FROM dbo.Products
WHERE Id = @Id;";
        command.Parameters.AddWithValue("@Id", id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return ReadProduct(reader);
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT Id, Name, Description, Price, Stock, CreatedAt
FROM dbo.Products
ORDER BY CreatedAt DESC, Name ASC;";

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var products = new List<Product>();

        while (await reader.ReadAsync(cancellationToken))
        {
            products.Add(ReadProduct(reader));
        }

        return products;
    }

    public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(product);

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO dbo.Products (Id, Name, Description, Price, Stock, CreatedAt)
VALUES (@Id, @Name, @Description, @Price, @Stock, @CreatedAt);";
        AddProductParameters(command, product);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(product);

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE dbo.Products
SET Name = @Name,
    Description = @Description,
    Price = @Price,
    Stock = @Stock
WHERE Id = @Id;";
        AddProductParameters(command, product);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM dbo.Products WHERE Id = @Id;";
        command.Parameters.AddWithValue("@Id", id);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static Product ReadProduct(SqlDataReader reader)
    {
        var id = reader.GetGuid(reader.GetOrdinal("Id"));
        var name = reader.GetString(reader.GetOrdinal("Name"));
        var descriptionOrdinal = reader.GetOrdinal("Description");
        var description = reader.IsDBNull(descriptionOrdinal)
            ? null
            : reader.GetString(descriptionOrdinal);
        var price = reader.GetDecimal(reader.GetOrdinal("Price"));
        var stock = reader.GetInt32(reader.GetOrdinal("Stock"));
        var createdAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"));

        return new Product(id, name, description, price, stock, createdAt);
    }

    private static void AddProductParameters(SqlCommand command, Product product)
    {
        command.Parameters.AddWithValue("@Id", product.Id);
        command.Parameters.Add(new SqlParameter("@Name", System.Data.SqlDbType.NVarChar, 100) { Value = product.Name });
        command.Parameters.Add(new SqlParameter("@Description", System.Data.SqlDbType.NVarChar, 2000)
        {
            Value = (object?)product.Description ?? DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@Price", System.Data.SqlDbType.Decimal)
        {
            Precision = 18,
            Scale = 2,
            Value = product.Price
        });
        command.Parameters.AddWithValue("@Stock", product.Stock);
        command.Parameters.AddWithValue("@CreatedAt", product.CreatedAt);
    }
}
