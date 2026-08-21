using AutoMapper;
using ProductCatalog.Application.DTOs.Products;
using ProductCatalog.Domain.Entities;

namespace ProductCatalog.Application.Mapping;

public class ProductProfile : Profile
{
    public ProductProfile()
    {
        CreateMap<Product, ProductDto>();
        CreateMap<CreateProductDto, Product>()
            .ForMember(dest => dest.CreatedOn, opt => opt.MapFrom(_ => DateTime.UtcNow));
    }
}
