using AutoMapper;
using ProductCatalog.Application.DTOs.Items;
using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Application.Mapping;

public class ItemProfile : Profile
{
    public ItemProfile()
    {
        CreateMap<Item, ItemDto>();
        CreateMap<CreateItemDto, Item>();
    }
}
