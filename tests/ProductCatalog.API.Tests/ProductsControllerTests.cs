using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using ProductCatalog.Application.DTOs.Auth;
using ProductCatalog.Application.DTOs.Products;

namespace ProductCatalog.API.Tests;

public class ProductsControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public ProductsControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task AuthenticateAsync()
    {
        var loginDto = new LoginRequestDto { Username = "admin", Password = "P@ssw0rd123" };
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", loginDto);
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var tokenResponse = await loginResponse.Content.ReadFromJsonAsync<TokenResponseDto>(JsonOptions);
        tokenResponse.Should().NotBeNull();

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokenResponse!.AccessToken);
    }

    [Fact]
    public async Task GetAll_WithoutAuth_ShouldReturn401()
    {
        // Act
        var response = await _client.GetAsync("/api/v1/products");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateAndGetProduct_ShouldWork()
    {
        // Arrange
        await AuthenticateAsync();
        var createDto = new CreateProductDto { ProductName = "Integration Test Product", CreatedBy = "test" };

        // Act - Create
        var createResponse = await _client.PostAsJsonAsync("/api/v1/products", createDto);

        // Assert - Create
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResponse.Content.ReadFromJsonAsync<ProductDto>(JsonOptions);
        created.Should().NotBeNull();
        created!.ProductName.Should().Be("Integration Test Product");
        created.Id.Should().BeGreaterThan(0);

        // Act - GetById
        var getResponse = await _client.GetAsync($"/api/v1/products/{created.Id}");

        // Assert - GetById
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetched = await getResponse.Content.ReadFromJsonAsync<ProductDto>(JsonOptions);
        fetched.Should().NotBeNull();
        fetched!.ProductName.Should().Be("Integration Test Product");
    }

    [Fact]
    public async Task UpdateProduct_ShouldReturnUpdated()
    {
        // Arrange
        await AuthenticateAsync();
        var createDto = new CreateProductDto { ProductName = "To Update", CreatedBy = "test" };
        var createResponse = await _client.PostAsJsonAsync("/api/v1/products", createDto);
        var created = await createResponse.Content.ReadFromJsonAsync<ProductDto>(JsonOptions);

        var updateDto = new UpdateProductDto { ProductName = "Updated Name", ModifiedBy = "tester" };

        // Act
        var updateResponse = await _client.PutAsJsonAsync($"/api/v1/products/{created!.Id}", updateDto);

        // Assert
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await updateResponse.Content.ReadFromJsonAsync<ProductDto>(JsonOptions);
        updated!.ProductName.Should().Be("Updated Name");
    }

    [Fact]
    public async Task DeleteProduct_ShouldReturn204()
    {
        // Arrange
        await AuthenticateAsync();
        var createDto = new CreateProductDto { ProductName = "To Delete", CreatedBy = "test" };
        var createResponse = await _client.PostAsJsonAsync("/api/v1/products", createDto);
        var created = await createResponse.Content.ReadFromJsonAsync<ProductDto>(JsonOptions);

        // Act
        var deleteResponse = await _client.DeleteAsync($"/api/v1/products/{created!.Id}");

        // Assert
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify it's gone
        var getResponse = await _client.GetAsync($"/api/v1/products/{created.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetProduct_WhenNotFound_ShouldReturn404()
    {
        // Arrange
        await AuthenticateAsync();

        // Act
        var response = await _client.GetAsync("/api/v1/products/99999");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateProduct_WithInvalidData_ShouldReturn400()
    {
        // Arrange
        await AuthenticateAsync();
        var dto = new CreateProductDto { ProductName = "", CreatedBy = "" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/products", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
