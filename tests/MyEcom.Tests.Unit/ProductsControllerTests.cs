using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using MyEcom.Api.Controllers;
using MyEcom.Application.Interfaces;
using MyEcom.Domain.Entities;
using Xunit;

namespace MyEcom.Tests.Unit;

public class ProductsControllerTests
{
    [Fact]
    public async Task GetAll_ReturnsOk_WithProducts()
    {
        // Arrange
        var mockService = new Mock<IProductService>();
        mockService.Setup(s => s.GetProductsAsync()).ReturnsAsync(new[]
        {
            new Product { Id = Guid.NewGuid(), Name = "P1", ProductCode = "C1", Price = 10m }
        });

        var logger = new Mock<ILogger<ProductsController>>();

        var controller = new ProductsController(mockService.Object, logger.Object);

        // provide a fake HttpContext with Scheme and Host
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
            {
                Request = { Scheme = "http", Host = new HostString("localhost") },
                User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "1"), new Claim(ClaimTypes.Name, "tester") }, "Test"))
            }
        };

        // Act
        var result = await controller.GetAll();

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(ok.Value);
    }

    [Fact]
    public async Task GetById_ReturnsBadRequest_OnEmptyGuid()
    {
        var mockService = new Mock<IProductService>();
        var logger = new Mock<ILogger<ProductsController>>();
        var controller = new ProductsController(mockService.Object, logger.Object);
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        var result = await controller.GetById(Guid.Empty);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Create_ReturnsCreated_OnValidDto()
    {
        var mockService = new Mock<IProductService>();
        var logger = new Mock<ILogger<ProductsController>>();

        var created = new Product { Id = Guid.NewGuid(), ProductCode = "C2", Name = "New" , Price = 1m };
        mockService.Setup(s => s.CreateProductAsync(It.IsAny<Product>(), It.IsAny<byte[]>(), It.IsAny<string>())).ReturnsAsync(created);

        var controller = new ProductsController(mockService.Object, logger.Object);
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        var dto = new ProductFormDto { ProductCode = "C2", Name = "New", Price = 1m, MinimumQuantity = 1, DiscountRate = 0 };

        var result = await controller.Create(dto);

        Assert.IsType<CreatedAtActionResult>(result);
    }

    [Fact]
    public async Task Update_ReturnsNotFound_WhenServiceReturnsNull()
    {
        var mockService = new Mock<IProductService>();
        var logger = new Mock<ILogger<ProductsController>>();
        mockService.Setup(s => s.UpdateProductAsync(It.IsAny<Guid>(), It.IsAny<Product>(), It.IsAny<byte[]>(), It.IsAny<string>())).ReturnsAsync((Product?)null);

        var controller = new ProductsController(mockService.Object, logger.Object);
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        var dto = new ProductFormDto { ProductCode = "C3", Name = "X", Price = 1m, MinimumQuantity = 1, DiscountRate = 0 };

        var result = await controller.Update(Guid.NewGuid(), dto);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task Delete_ReturnsNoContent_WhenDeleted()
    {
        var mockService = new Mock<IProductService>();
        var logger = new Mock<ILogger<ProductsController>>();
        mockService.Setup(s => s.DeleteProductAsync(It.IsAny<Guid>())).ReturnsAsync(true);

        var controller = new ProductsController(mockService.Object, logger.Object);
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        var result = await controller.Delete(Guid.NewGuid());

        Assert.IsType<NoContentResult>(result);
    }
}
