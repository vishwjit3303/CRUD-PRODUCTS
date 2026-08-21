using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductCatalog.Application.DTOs.Items;
using ProductCatalog.Application.Interfaces;

namespace ProductCatalog.API.Controllers.v1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
public class ItemsController : ControllerBase
{
    private readonly IItemService _itemService;

    public ItemsController(IItemService itemService)
    {
        _itemService = itemService;
    }

    /// <summary>
    /// Gets all items for a product.
    /// </summary>
    [HttpGet("api/v{version:apiVersion}/products/{productId:int}/items")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByProductId(
        int productId,
        CancellationToken cancellationToken = default)
    {
        var result = await _itemService.GetByProductIdAsync(productId, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Adds an item to a product.
    /// </summary>
    [HttpPost("api/v{version:apiVersion}/products/{productId:int}/items")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(
        int productId,
        [FromBody] CreateItemDto dto,
        CancellationToken cancellationToken = default)
    {
        var result = await _itemService.CreateAsync(productId, dto, cancellationToken);
        return CreatedAtAction(nameof(GetByProductId), new { productId = result.ProductId, version = "1.0" }, result);
    }

    /// <summary>
    /// Updates an item.
    /// </summary>
    [HttpPut("api/v{version:apiVersion}/items/{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateItemDto dto,
        CancellationToken cancellationToken = default)
    {
        var result = await _itemService.UpdateAsync(id, dto, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Deletes an item.
    /// </summary>
    [HttpDelete("api/v{version:apiVersion}/items/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken = default)
    {
        await _itemService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
