using AutoMapper;
using EDA_Customer.Dto;
using EDA_Customer.Model;

namespace EDA_Customer.Helper;

public class MappingProfiles : Profile
{
    public MappingProfiles()
    {
        CreateMap<Customer, CustomerDto>();
        CreateMap<CustomerDto, Customer>();

        CreateMap<Product, ProductDto>();
        CreateMap<ProductDto, Product>();
    }
}