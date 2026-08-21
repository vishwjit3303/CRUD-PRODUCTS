using ProductCatalog.Application.DTOs.Items;

namespace ProductCatalog.Application.Interfaces;

public interface IItemService
{
    Task<IReadOnlyList<ItemDto>> GetByProductIdAsync(int productId, CancellationToken cancellationToken = default);
    Task<ItemDto> CreateAsync(int productId, CreateItemDto dto, CancellationToken cancellationToken = default);
    Task<ItemDto> UpdateAsync(int id, UpdateItemDto dto, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
