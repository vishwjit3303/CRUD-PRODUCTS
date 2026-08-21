using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Infrastructure.Data;
using ProductCatalog.Infrastructure.Repositories;

namespace ProductCatalog.Infrastructure.Tests;

public class ProductRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ProductRepository _sut;

    public ProductRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;

        _context = new ApplicationDbContext(options);
        _context.Database.OpenConnection();
        _context.Database.EnsureCreated();

        _sut = new ProductRepository(_context);
    }

    [Fact]
    public async Task AddAsync_ShouldAddProduct()
    {
        // Arrange
        var product = new Product
        {
            ProductName = "Test Product",
            CreatedBy = "admin",
            CreatedOn = DateTime.UtcNow
        };

        // Act
        await _sut.AddAsync(product);
        await _context.SaveChangesAsync();

        // Assert
        var found = await _context.Products.FirstOrDefaultAsync(p => p.ProductName == "Test Product");
        found.Should().NotBeNull();
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnProduct()
    {
        // Arrange
        var product = new Product
        {
            ProductName = "Findable",
            CreatedBy = "admin",
            CreatedOn = DateTime.UtcNow
        };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Act
        var result = await _sut.GetByIdAsync(product.Id);

        // Assert
        result.Should().NotBeNull();
        result!.ProductName.Should().Be("Findable");
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnPagedResults()
    {
        // Arrange
        for (int i = 0; i < 15; i++)
        {
            _context.Products.Add(new Product
            {
                ProductName = $"Product {i}",
                CreatedBy = "admin",
                CreatedOn = DateTime.UtcNow
            });
        }
        await _context.SaveChangesAsync();

        // Act
        var (items, totalCount) = await _sut.GetAllAsync(2, 5);

        // Assert
        totalCount.Should().Be(15);
        items.Should().HaveCount(5);
    }

    [Fact]
    public async Task ExistsAsync_WhenExists_ShouldReturnTrue()
    {
        // Arrange
        var product = new Product
        {
            ProductName = "Exists",
            CreatedBy = "admin",
            CreatedOn = DateTime.UtcNow
        };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Act
        var result = await _sut.ExistsAsync(product.Id);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task ExistsAsync_WhenNotExists_ShouldReturnFalse()
    {
        // Act
        var result = await _sut.ExistsAsync(99999);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task Delete_ShouldRemoveProduct()
    {
        // Arrange
        var product = new Product
        {
            ProductName = "To Delete",
            CreatedBy = "admin",
            CreatedOn = DateTime.UtcNow
        };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Act
        _sut.Delete(product);
        await _context.SaveChangesAsync();

        // Assert
        var found = await _context.Products.FindAsync(product.Id);
        found.Should().BeNull();
    }

    public void Dispose()
    {
        _context.Database.CloseConnection();
        _context.Dispose();
        GC.SuppressFinalize(this);
    }
}
