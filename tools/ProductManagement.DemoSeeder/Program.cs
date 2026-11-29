using Microsoft.Data.SqlClient;
using ProductManagement.Domain.Entities;
using ProductManagement.Infrastructure.Persistence;
using ProductManagement.Infrastructure.Security;

const string demoEmail = "demo@example.com";
const string demoPassword = "DemoUser!2026";

var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__ProductManagement")
    ?? throw new InvalidOperationException(
        "Set ConnectionStrings__ProductManagement for local demo initialization.");

var factory = new SqlConnectionFactory(connectionString);
var passwordHasher = new MicrosoftPasswordHasher();

await using var connection = factory.CreateConnection();
await connection.OpenAsync();

await using (var command = connection.CreateCommand())
{
    command.CommandText = @"
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email = @Email)
BEGIN
    INSERT INTO dbo.Users (Id, Name, Email, PasswordHash, CreatedAt)
    VALUES (@Id, @Name, @Email, @PasswordHash, SYSUTCDATETIME());
END;";
    command.Parameters.AddWithValue("@Id", Guid.Parse("11111111-1111-1111-1111-111111111111"));
    command.Parameters.Add(new SqlParameter("@Name", System.Data.SqlDbType.NVarChar, 200)
    {
        Value = "Demo User"
    });
    command.Parameters.Add(new SqlParameter("@Email", System.Data.SqlDbType.NVarChar, 320)
    {
        Value = demoEmail
    });
    command.Parameters.Add(new SqlParameter("@PasswordHash", System.Data.SqlDbType.NVarChar, 512)
    {
        Value = passwordHasher.HashPassword(demoPassword)
    });

    await command.ExecuteNonQueryAsync();
}

var products = new[]
{
    (Name: "Wireless Mechanical Keyboard", Description: "Compact mechanical keyboard with silent tactile switches.", Price: 89.90m, Stock: 24),
    (Name: "Ergonomic Wireless Mouse", Description: "Comfortable vertical mouse for long work sessions.", Price: 49.50m, Stock: 18),
    (Name: "27-inch QHD Monitor", Description: "Low-blue-light QHD monitor with a slim three-side bezel.", Price: 329.00m, Stock: 9),
    (Name: "USB-C Docking Station", Description: "Single-cable dock with HDMI, Ethernet, USB-A and USB-C ports.", Price: 119.95m, Stock: 14),
    (Name: "Noise-Cancelling Headphones", Description: "Over-ear wireless headphones for focused work and travel.", Price: 179.00m, Stock: 7),
    (Name: "Laptop Stand", Description: "Adjustable aluminum stand for ergonomic laptop positioning.", Price: 39.90m, Stock: 31),
    (Name: "Portable SSD 1TB", Description: "Fast external solid-state drive in a durable pocket-size enclosure.", Price: 129.00m, Stock: 12),
    (Name: "1080p HD Webcam", Description: "Wide-angle webcam with stereo microphone and privacy cover.", Price: 69.95m, Stock: 0),
    (Name: "Smart Desk Lamp", Description: "Dimmable LED lamp with adjustable temperature and USB charging.", Price: 54.50m, Stock: 20),
    (Name: "Woven Desk Mat", Description: "Large stitched-edge desk mat for keyboard and mouse.", Price: 28.00m, Stock: 27)
};

foreach (var productSeed in products)
{
    await using var command = connection.CreateCommand();
    command.CommandText = @"
IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Name = @Name)
BEGIN
    INSERT INTO dbo.Products (Id, Name, Description, Price, Stock, CreatedAt)
    VALUES (@Id, @Name, @Description, @Price, @Stock, SYSUTCDATETIME());
END;";
    command.Parameters.AddWithValue("@Id", Guid.NewGuid());
    command.Parameters.Add(new SqlParameter("@Name", System.Data.SqlDbType.NVarChar, 100)
    {
        Value = productSeed.Name
    });
    command.Parameters.Add(new SqlParameter("@Description", System.Data.SqlDbType.NVarChar, 2000)
    {
        Value = (object?)productSeed.Description ?? DBNull.Value
    });
    command.Parameters.Add(new SqlParameter("@Price", System.Data.SqlDbType.Decimal)
    {
        Precision = 18,
        Scale = 2,
        Value = productSeed.Price
    });
    command.Parameters.AddWithValue("@Stock", productSeed.Stock);

    await command.ExecuteNonQueryAsync();
}

Console.WriteLine("Local demo data initialized successfully.");
