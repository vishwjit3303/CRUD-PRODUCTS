using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Moq;
using ProductCatalog.Application.DTOs.Products;
using ProductCatalog.Application.Interfaces;
using ProductCatalog.Application.Mapping;
using ProductCatalog.Application.Services;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Exceptions;

namespace ProductCatalog.Application.Tests;

public class ProductServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IProductRepository> _productRepoMock;
    private readonly IMapper _mapper;
    private readonly Mock<IValidator<CreateProductDto>> _createValidatorMock;
    private readonly Mock<IValidator<UpdateProductDto>> _updateValidatorMock;
    private readonly ProductService _sut;

    public ProductServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _productRepoMock = new Mock<IProductRepository>();
        _unitOfWorkMock.Setup(u => u.Products).Returns(_productRepoMock.Object);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAutoMapper(cfg => cfg.AddProfile<ProductProfile>());
        var provider = services.BuildServiceProvider();
        _mapper = provider.GetRequiredService<IMapper>();

        _createValidatorMock = new Mock<IValidator<CreateProductDto>>();
        _updateValidatorMock = new Mock<IValidator<UpdateProductDto>>();

        _sut = new ProductService(
            _unitOfWorkMock.Object,
            _mapper,
            _createValidatorMock.Object,
            _updateValidatorMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnPagedResult()
    {
        // Arrange
        var products = new List<Product>
        {
            new() { Id = 1, ProductName = "Product 1", CreatedBy = "admin", CreatedOn = DateTime.UtcNow },
            new() { Id = 2, ProductName = "Product 2", CreatedBy = "admin", CreatedOn = DateTime.UtcNow }
        };
        _productRepoMock
            .Setup(r => r.GetAllAsync(1, 10, default))
            .ReturnsAsync((products.AsReadOnly(), 2));

        // Act
        var result = await _sut.GetAllAsync(1, 10);

        // Assert
        result.Items.Should().HaveCount(2);
        result.TotalCount.Should().Be(2);
        result.Page.Should().Be(1);
    }

    [Fact]
    public async Task GetByIdAsync_WhenProductExists_ShouldReturnProduct()
    {
        // Arrange
        var product = new Product { Id = 1, ProductName = "Test Product", CreatedBy = "admin", CreatedOn = DateTime.UtcNow };
        _productRepoMock.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync(product);

        // Act
        var result = await _sut.GetByIdAsync(1);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(1);
        result.ProductName.Should().Be("Test Product");
    }

    [Fact]
    public async Task GetByIdAsync_WhenProductNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        _productRepoMock.Setup(r => r.GetByIdAsync(999, default)).ReturnsAsync((Product?)null);

        // Act
        var act = () => _sut.GetByIdAsync(999);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_WithValidData_ShouldCreateAndReturnProduct()
    {
        // Arrange
        var dto = new CreateProductDto { ProductName = "New Product", CreatedBy = "admin" };
        _createValidatorMock
            .Setup(v => v.ValidateAsync(dto, default))
            .ReturnsAsync(new ValidationResult());
        _productRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Product>(), default))
            .ReturnsAsync((Product p, CancellationToken _) => p);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        // Act
        var result = await _sut.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.ProductName.Should().Be("New Product");
        result.CreatedBy.Should().Be("admin");
        _productRepoMock.Verify(r => r.AddAsync(It.IsAny<Product>(), default), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithInvalidData_ShouldThrowBadRequestException()
    {
        // Arrange
        var dto = new CreateProductDto { ProductName = "", CreatedBy = "" };
        var failures = new List<ValidationFailure>
        {
            new("ProductName", "Product name is required."),
            new("CreatedBy", "CreatedBy is required.")
        };
        _createValidatorMock
            .Setup(v => v.ValidateAsync(dto, default))
            .ReturnsAsync(new ValidationResult(failures));

        // Act
        var act = () => _sut.CreateAsync(dto);

        // Assert
        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage("Validation failed.");
    }

    [Fact]
    public async Task UpdateAsync_WithValidData_ShouldUpdateAndReturnProduct()
    {
        // Arrange
        var product = new Product { Id = 1, ProductName = "Old Name", CreatedBy = "admin", CreatedOn = DateTime.UtcNow };
        var dto = new UpdateProductDto { ProductName = "Updated Name", ModifiedBy = "admin" };

        _updateValidatorMock
            .Setup(v => v.ValidateAsync(dto, default))
            .ReturnsAsync(new ValidationResult());
        _productRepoMock.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync(product);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        // Act
        var result = await _sut.UpdateAsync(1, dto);

        // Assert
        result.Should().NotBeNull();
        result.ProductName.Should().Be("Updated Name");
        result.ModifiedBy.Should().Be("admin");
        _productRepoMock.Verify(r => r.Update(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenProductNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        var dto = new UpdateProductDto { ProductName = "Updated", ModifiedBy = "admin" };
        _updateValidatorMock
            .Setup(v => v.ValidateAsync(dto, default))
            .ReturnsAsync(new ValidationResult());
        _productRepoMock.Setup(r => r.GetByIdAsync(999, default)).ReturnsAsync((Product?)null);

        // Act
        var act = () => _sut.UpdateAsync(999, dto);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task DeleteAsync_WhenProductExists_ShouldDelete()
    {
        // Arrange
        var product = new Product { Id = 1, ProductName = "Test", CreatedBy = "admin", CreatedOn = DateTime.UtcNow };
        _productRepoMock.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync(product);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        // Act
        await _sut.DeleteAsync(1);

        // Assert
        _productRepoMock.Verify(r => r.Delete(product), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenProductNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        _productRepoMock.Setup(r => r.GetByIdAsync(999, default)).ReturnsAsync((Product?)null);

        // Act
        var act = () => _sut.DeleteAsync(999);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
