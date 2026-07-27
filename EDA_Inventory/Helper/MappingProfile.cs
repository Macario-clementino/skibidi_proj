using AutoMapper;
using EDA_Inventory.Model;

namespace EDA_Inventory.Helper;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<Product, ProductDto>();
        CreateMap<ProductDto,  Product>();
    }
}