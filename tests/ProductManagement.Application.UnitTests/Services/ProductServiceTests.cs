using Moq;
using ProductManagement.Application.Abstractions;
using ProductManagement.Application.DTOs;
using ProductManagement.Application.Exceptions;
using ProductManagement.Application.Services;
using ProductManagement.Domain.Entities;

namespace ProductManagement.Application.UnitTests.Services;

public sealed class ProductServiceTests
{
    private readonly Mock<IProductRepository> _repository = new();

    [Fact]
    public async Task CreateAsync_persists_and_returns_product()
    {
        var sut = new ProductService(_repository.Object);

        var response = await sut.CreateAsync(new CreateProductRequest("Keyboard", "Mechanical", 125m, 10));

        Assert.Equal("Keyboard", response.Name);
        Assert.Equal(125m, response.Price);
        Assert.Equal(10, response.Stock);
        _repository.Verify(repository => repository.AddAsync(
            It.Is<Product>(product => product.Name == "Keyboard"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAllAsync_maps_repository_products()
    {
        _repository.Setup(repository => repository.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new Product("Mouse", null, 25m, 4) });

        var response = await new ProductService(_repository.Object).GetAllAsync();

        Assert.Single(response);
        Assert.Equal("Mouse", response[0].Name);
    }

    [Fact]
    public async Task GetByIdAsync_returns_not_found_for_missing_product()
    {
        var id = Guid.NewGuid();

        await Assert.ThrowsAsync<ProductNotFoundException>(() =>
            new ProductService(_repository.Object).GetByIdAsync(id));
    }

    [Fact]
    public async Task UpdateAsync_updates_existing_product()
    {
        var product = new Product("Mouse", null, 25m, 4);
        _repository.Setup(repository => repository.GetByIdAsync(product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        var response = await new ProductService(_repository.Object).UpdateAsync(
            product.Id,
            new UpdateProductRequest("Gaming mouse", "Updated", 30m, 8));

        Assert.Equal("Gaming mouse", response.Name);
        Assert.Equal(30m, response.Price);
        Assert.Equal(8, response.Stock);
        _repository.Verify(repository => repository.UpdateAsync(product, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_rejects_missing_product()
    {
        await Assert.ThrowsAsync<ProductNotFoundException>(() =>
            new ProductService(_repository.Object).UpdateAsync(
                Guid.NewGuid(),
                new UpdateProductRequest("Mouse", null, 25m, 4)));
    }

    [Fact]
    public async Task UpdateAsync_rejects_invalid_product_information()
    {
        var product = new Product("Mouse", null, 25m, 4);
        _repository.Setup(repository => repository.GetByIdAsync(product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            new ProductService(_repository.Object).UpdateAsync(
                product.Id,
                new UpdateProductRequest("", null, 0m, -1)));

        _repository.Verify(repository => repository.UpdateAsync(
            It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_rejects_missing_product()
    {
        _repository.Setup(repository => repository.DeleteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<ProductNotFoundException>(() =>
            new ProductService(_repository.Object).DeleteAsync(Guid.NewGuid()));
    }
}
