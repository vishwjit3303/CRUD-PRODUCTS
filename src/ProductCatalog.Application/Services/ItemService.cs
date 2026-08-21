using AutoMapper;
using FluentValidation;
using ProductCatalog.Application.DTOs.Items;
using ProductCatalog.Application.Interfaces;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Exceptions;

namespace ProductCatalog.Application.Services;

public class ItemService : IItemService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateItemDto> _createValidator;
    private readonly IValidator<UpdateItemDto> _updateValidator;

    public ItemService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IValidator<CreateItemDto> createValidator,
        IValidator<UpdateItemDto> updateValidator)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<IReadOnlyList<ItemDto>> GetByProductIdAsync(int productId, CancellationToken cancellationToken = default)
    {
        var productExists = await _unitOfWork.Products.ExistsAsync(productId, cancellationToken);
        if (!productExists)
            throw new NotFoundException(nameof(Product), productId);

        var items = await _unitOfWork.Items.GetByProductIdAsync(productId, cancellationToken);
        return _mapper.Map<IReadOnlyList<ItemDto>>(items);
    }

    public async Task<ItemDto> CreateAsync(int productId, CreateItemDto dto, CancellationToken cancellationToken = default)
    {
        var validationResult = await _createValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            throw new BadRequestException("Validation failed.", errors);
        }

        var productExists = await _unitOfWork.Products.ExistsAsync(productId, cancellationToken);
        if (!productExists)
            throw new NotFoundException(nameof(Product), productId);

        var item = _mapper.Map<Item>(dto);
        item.ProductId = productId;

        await _unitOfWork.Items.AddAsync(item, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return _mapper.Map<ItemDto>(item);
    }

    public async Task<ItemDto> UpdateAsync(int id, UpdateItemDto dto, CancellationToken cancellationToken = default)
    {
        var validationResult = await _updateValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            throw new BadRequestException("Validation failed.", errors);
        }

        var item = await _unitOfWork.Items.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Item), id);

        item.Quantity = dto.Quantity;

        _unitOfWork.Items.Update(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return _mapper.Map<ItemDto>(item);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var item = await _unitOfWork.Items.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Item), id);

        _unitOfWork.Items.Delete(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
