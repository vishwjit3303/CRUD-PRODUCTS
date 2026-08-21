using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Application.Interfaces;

public interface IItemRepository
{
    Task<IReadOnlyList<Item>> GetByProductIdAsync(int productId, CancellationToken cancellationToken = default);
    Task<Item?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Item> AddAsync(Item item, CancellationToken cancellationToken = default);
    void Update(Item item);
    void Delete(Item item);
}
