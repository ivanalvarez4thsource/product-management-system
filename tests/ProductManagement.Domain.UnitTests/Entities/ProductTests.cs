using ProductManagement.Domain.Entities;

namespace ProductManagement.Domain.UnitTests.Entities;

public sealed class ProductTests
{
    [Fact]
    public void Valid_product_can_be_created()
    {
        var product = new Product("Keyboard", "Mechanical keyboard", 125.50m, 10);

        Assert.NotEqual(Guid.Empty, product.Id);
        Assert.Equal("Keyboard", product.Name);
        Assert.Equal("Mechanical keyboard", product.Description);
        Assert.Equal(125.50m, product.Price);
        Assert.Equal(10, product.Stock);
        Assert.Equal(DateTimeKind.Utc, product.CreatedAt.Kind);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("A name that is deliberately longer than one hundred characters and therefore invalid for a product in this catalog system")]
    public void Invalid_name_is_rejected(string name)
    {
        Assert.Throws<ArgumentException>(() => new Product(name, null, 10m, 0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.01)]
    public void Invalid_price_is_rejected(double price)
    {
        Assert.Throws<ArgumentException>(() => new Product("Keyboard", null, (decimal)price, 0));
    }

    [Fact]
    public void Negative_stock_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => new Product("Keyboard", null, 10m, -1));
    }

    [Fact]
    public void Update_enforces_rules_and_preserves_identity_and_created_at()
    {
        var product = new Product("Keyboard", null, 10m, 5);
        var id = product.Id;
        var createdAt = product.CreatedAt;

        product.Update("Ergonomic keyboard", "Updated", 20m, 7);

        Assert.Equal(id, product.Id);
        Assert.Equal(createdAt, product.CreatedAt);
        Assert.Equal("Ergonomic keyboard", product.Name);
        Assert.Equal("Updated", product.Description);
        Assert.Equal(20m, product.Price);
        Assert.Equal(7, product.Stock);
    }

    [Fact]
    public void Invalid_update_is_rejected()
    {
        var product = new Product("Keyboard", null, 10m, 5);

        Assert.Throws<ArgumentException>(() => product.Update("Keyboard", null, 0m, 5));
    }

    [Fact]
    public void Description_over_2000_characters_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => new Product("Keyboard", new string('x', 2001), 10m, 5));
    }
}
