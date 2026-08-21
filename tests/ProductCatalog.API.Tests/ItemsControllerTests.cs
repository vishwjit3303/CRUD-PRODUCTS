using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using ProductCatalog.Application.DTOs.Auth;
using ProductCatalog.Application.DTOs.Items;
using ProductCatalog.Application.DTOs.Products;

namespace ProductCatalog.API.Tests;

public class ItemsControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public ItemsControllerTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task AuthenticateAsync()
    {
        var loginDto = new LoginRequestDto { Username = "admin", Password = "P@ssw0rd123" };
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", loginDto);
        var tokenResponse = await loginResponse.Content.ReadFromJsonAsync<TokenResponseDto>(JsonOptions);
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokenResponse!.AccessToken);
    }

    private async Task<ProductDto> CreateTestProductAsync()
    {
        var dto = new CreateProductDto { ProductName = "Test Product", CreatedBy = "test" };
        var response = await _client.PostAsJsonAsync("/api/v1/products", dto);
        return (await response.Content.ReadFromJsonAsync<ProductDto>(JsonOptions))!;
    }

    [Fact]
    public async Task CreateAndGetItems_ShouldWork()
    {
        // Arrange
        await AuthenticateAsync();
        var product = await CreateTestProductAsync();
        var createDto = new CreateItemDto { Quantity = 10 };

        // Act - Create
        var createResponse = await _client.PostAsJsonAsync($"/api/v1/products/{product.Id}/items", createDto);

        // Assert - Create
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResponse.Content.ReadFromJsonAsync<ItemDto>(JsonOptions);
        created.Should().NotBeNull();
        created!.Quantity.Should().Be(10);
        created.ProductId.Should().Be(product.Id);

        // Act - Get
        var getResponse = await _client.GetAsync($"/api/v1/products/{product.Id}/items");

        // Assert - Get
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var items = await getResponse.Content.ReadFromJsonAsync<List<ItemDto>>(JsonOptions);
        items.Should().NotBeEmpty();
    }

    [Fact]
    public async Task UpdateItem_ShouldReturnUpdated()
    {
        // Arrange
        await AuthenticateAsync();
        var product = await CreateTestProductAsync();
        var createResponse = await _client.PostAsJsonAsync($"/api/v1/products/{product.Id}/items",
            new CreateItemDto { Quantity = 5 });
        var created = await createResponse.Content.ReadFromJsonAsync<ItemDto>(JsonOptions);

        // Act
        var updateResponse = await _client.PutAsJsonAsync($"/api/v1/items/{created!.Id}",
            new UpdateItemDto { Quantity = 20 });

        // Assert
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await updateResponse.Content.ReadFromJsonAsync<ItemDto>(JsonOptions);
        updated!.Quantity.Should().Be(20);
    }

    [Fact]
    public async Task DeleteItem_ShouldReturn204()
    {
        // Arrange
        await AuthenticateAsync();
        var product = await CreateTestProductAsync();
        var createResponse = await _client.PostAsJsonAsync($"/api/v1/products/{product.Id}/items",
            new CreateItemDto { Quantity = 5 });
        var created = await createResponse.Content.ReadFromJsonAsync<ItemDto>(JsonOptions);

        // Act
        var deleteResponse = await _client.DeleteAsync($"/api/v1/items/{created!.Id}");

        // Assert
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task CreateItem_WithInvalidQuantity_ShouldReturn400()
    {
        // Arrange
        await AuthenticateAsync();
        var product = await CreateTestProductAsync();

        // Act
        var response = await _client.PostAsJsonAsync($"/api/v1/products/{product.Id}/items",
            new CreateItemDto { Quantity = 0 });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetItems_ForNonExistentProduct_ShouldReturn404()
    {
        // Arrange
        await AuthenticateAsync();

        // Act
        var response = await _client.GetAsync("/api/v1/products/99999/items");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
