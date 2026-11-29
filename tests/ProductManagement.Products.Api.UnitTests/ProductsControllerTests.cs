using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ProductManagement.Application.Abstractions;
using ProductManagement.Application.DTOs;
using ProductManagement.Application.Services;
using ProductManagement.Domain.Entities;
using ProductManagement.Products.Api.Controllers;

namespace ProductManagement.Products.Api.UnitTests;

public sealed class ProductsControllerTests
{
    [Fact]
    public async Task create_returns_201()
    {
        var controller = CreateController(out _);

        var result = await controller.Create(
            new CreateProductRequest("Keyboard", null, 10m, 5),
            CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        Assert.IsType<ProductResponse>(created.Value);
    }

    [Fact]
    public async Task get_by_id_returns_404_for_missing_product()
    {
        var repository = new Mock<IProductRepository>();
        repository.Setup(repository => repository.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);
        var controller = CreateController(repository);

        var result = await controller.GetById(Guid.NewGuid(), CancellationToken.None);

        var problem = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status404NotFound, problem.StatusCode);
    }

    [Fact]
    public async Task update_returns_400_for_invalid_product()
    {
        var repository = new Mock<IProductRepository>();
        var id = Guid.NewGuid();
        repository.Setup(repository => repository.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Product(id, "Keyboard", null, 10m, 5, DateTime.UtcNow));
        var controller = CreateController(repository);

        var result = await controller.Update(id,
            new UpdateProductRequest("", null, 0m, -1),
            CancellationToken.None);

        var problem = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.StatusCode);
    }

    [Fact]
    public async Task delete_returns_204()
    {
        var repository = new Mock<IProductRepository>();
        repository.Setup(repository => repository.DeleteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var controller = CreateController(repository);

        var result = await controller.Delete(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task delete_returns_404_when_missing()
    {
        var repository = new Mock<IProductRepository>();
        repository.Setup(repository => repository.DeleteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var controller = CreateController(repository);

        var result = await controller.Delete(Guid.NewGuid(), CancellationToken.None);

        var problem = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, problem.StatusCode);
    }

    [Fact]
    public async Task get_all_returns_200()
    {
        var repository = new Mock<IProductRepository>();
        repository.Setup(repository => repository.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Product>());
        var controller = CreateController(repository);

        var result = await controller.GetAll(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
    }

    private static ProductsController CreateController(out Mock<IProductRepository> repository)
    {
        repository = new Mock<IProductRepository>();
        return CreateController(repository);
    }

    private static ProductsController CreateController(Mock<IProductRepository> repository) =>
        new(new ProductService(repository.Object));
}
