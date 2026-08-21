using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Moq;
using ProductCatalog.Application.DTOs.Items;
using ProductCatalog.Application.Interfaces;
using ProductCatalog.Application.Mapping;
using ProductCatalog.Application.Services;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Exceptions;

namespace ProductCatalog.Application.Tests;

public class ItemServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IItemRepository> _itemRepoMock;
    private readonly Mock<IProductRepository> _productRepoMock;
    private readonly IMapper _mapper;
    private readonly Mock<IValidator<CreateItemDto>> _createValidatorMock;
    private readonly Mock<IValidator<UpdateItemDto>> _updateValidatorMock;
    private readonly ItemService _sut;

    public ItemServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _itemRepoMock = new Mock<IItemRepository>();
        _productRepoMock = new Mock<IProductRepository>();
        _unitOfWorkMock.Setup(u => u.Items).Returns(_itemRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.Products).Returns(_productRepoMock.Object);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAutoMapper(cfg => cfg.AddProfile<ItemProfile>());
        var provider = services.BuildServiceProvider();
        _mapper = provider.GetRequiredService<IMapper>();

        _createValidatorMock = new Mock<IValidator<CreateItemDto>>();
        _updateValidatorMock = new Mock<IValidator<UpdateItemDto>>();

        _sut = new ItemService(
            _unitOfWorkMock.Object,
            _mapper,
            _createValidatorMock.Object,
            _updateValidatorMock.Object);
    }

    [Fact]
    public async Task GetByProductIdAsync_WhenProductExists_ShouldReturnItems()
    {
        // Arrange
        _productRepoMock.Setup(r => r.ExistsAsync(1, default)).ReturnsAsync(true);
        var items = new List<Item>
        {
            new() { Id = 1, ProductId = 1, Quantity = 5 },
            new() { Id = 2, ProductId = 1, Quantity = 10 }
        };
        _itemRepoMock.Setup(r => r.GetByProductIdAsync(1, default)).ReturnsAsync(items.AsReadOnly());

        // Act
        var result = await _sut.GetByProductIdAsync(1);

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetByProductIdAsync_WhenProductNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        _productRepoMock.Setup(r => r.ExistsAsync(999, default)).ReturnsAsync(false);

        // Act
        var act = () => _sut.GetByProductIdAsync(999);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_WithValidData_ShouldCreateItem()
    {
        // Arrange
        var dto = new CreateItemDto { Quantity = 5 };
        _createValidatorMock
            .Setup(v => v.ValidateAsync(dto, default))
            .ReturnsAsync(new ValidationResult());
        _productRepoMock.Setup(r => r.ExistsAsync(1, default)).ReturnsAsync(true);
        _itemRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Item>(), default))
            .ReturnsAsync((Item i, CancellationToken _) => i);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        // Act
        var result = await _sut.CreateAsync(1, dto);

        // Assert
        result.Should().NotBeNull();
        result.Quantity.Should().Be(5);
        result.ProductId.Should().Be(1);
        _itemRepoMock.Verify(r => r.AddAsync(It.IsAny<Item>(), default), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithInvalidData_ShouldThrowBadRequestException()
    {
        // Arrange
        var dto = new CreateItemDto { Quantity = 0 };
        var failures = new List<ValidationFailure>
        {
            new("Quantity", "Quantity must be greater than zero.")
        };
        _createValidatorMock
            .Setup(v => v.ValidateAsync(dto, default))
            .ReturnsAsync(new ValidationResult(failures));

        // Act
        var act = () => _sut.CreateAsync(1, dto);

        // Assert
        await act.Should().ThrowAsync<BadRequestException>();
    }

    [Fact]
    public async Task CreateAsync_WhenProductNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        var dto = new CreateItemDto { Quantity = 5 };
        _createValidatorMock
            .Setup(v => v.ValidateAsync(dto, default))
            .ReturnsAsync(new ValidationResult());
        _productRepoMock.Setup(r => r.ExistsAsync(999, default)).ReturnsAsync(false);

        // Act
        var act = () => _sut.CreateAsync(999, dto);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task UpdateAsync_WithValidData_ShouldUpdateItem()
    {
        // Arrange
        var item = new Item { Id = 1, ProductId = 1, Quantity = 5 };
        var dto = new UpdateItemDto { Quantity = 10 };
        _updateValidatorMock
            .Setup(v => v.ValidateAsync(dto, default))
            .ReturnsAsync(new ValidationResult());
        _itemRepoMock.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync(item);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        // Act
        var result = await _sut.UpdateAsync(1, dto);

        // Assert
        result.Should().NotBeNull();
        result.Quantity.Should().Be(10);
        _itemRepoMock.Verify(r => r.Update(It.IsAny<Item>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenItemNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        var dto = new UpdateItemDto { Quantity = 10 };
        _updateValidatorMock
            .Setup(v => v.ValidateAsync(dto, default))
            .ReturnsAsync(new ValidationResult());
        _itemRepoMock.Setup(r => r.GetByIdAsync(999, default)).ReturnsAsync((Item?)null);

        // Act
        var act = () => _sut.UpdateAsync(999, dto);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task DeleteAsync_WhenItemExists_ShouldDelete()
    {
        // Arrange
        var item = new Item { Id = 1, ProductId = 1, Quantity = 5 };
        _itemRepoMock.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync(item);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        // Act
        await _sut.DeleteAsync(1);

        // Assert
        _itemRepoMock.Verify(r => r.Delete(item), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenItemNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        _itemRepoMock.Setup(r => r.GetByIdAsync(999, default)).ReturnsAsync((Item?)null);

        // Act
        var act = () => _sut.DeleteAsync(999);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
