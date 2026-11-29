namespace ProductManagement.Domain.Entities;

public sealed class Product
{
    public const int MaximumNameLength = 100;

    public Guid Id { get; }
    public string Name { get; private set; }
    public string? Description { get; private set; }
    public decimal Price { get; private set; }
    public int Stock { get; private set; }
    public DateTime CreatedAt { get; }

    public Product(string name, string? description, decimal price, int stock)
        : this(Guid.NewGuid(), name, description, price, stock, DateTime.UtcNow)
    {
    }

    public Product(Guid id, string name, string? description, decimal price, int stock, DateTime createdAt)
    {
        ValidateName(name);
        ValidateDescription(description);
        ValidatePrice(price);
        ValidateStock(stock);

        if (id == Guid.Empty)
        {
            throw new ArgumentException("A product identifier is required.", nameof(id));
        }

        Id = id;
        Name = name.Trim();
        Description = NormalizeDescription(description);
        Price = price;
        Stock = stock;
        CreatedAt = createdAt.Kind == DateTimeKind.Utc
            ? createdAt
            : createdAt.ToUniversalTime();
    }

    public void Update(string name, string? description, decimal price, int stock)
    {
        ValidateName(name);
        ValidateDescription(description);
        ValidatePrice(price);
        ValidateStock(stock);

        Name = name.Trim();
        Description = NormalizeDescription(description);
        Price = price;
        Stock = stock;
    }

    private static void ValidateName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (name.Trim().Length > MaximumNameLength)
        {
            throw new ArgumentException($"Product name cannot exceed {MaximumNameLength} characters.", nameof(name));
        }
    }

    private static void ValidateDescription(string? description)
    {
        if (description is not null && description.Length > 2000)
        {
            throw new ArgumentException("Product description cannot exceed 2000 characters.", nameof(description));
        }
    }

    private static void ValidatePrice(decimal price)
    {
        if (price <= 0)
        {
            throw new ArgumentException("Product price must be greater than zero.", nameof(price));
        }
    }

    private static void ValidateStock(int stock)
    {
        if (stock < 0)
        {
            throw new ArgumentException("Product stock cannot be negative.", nameof(stock));
        }
    }

    private static string? NormalizeDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();
}
