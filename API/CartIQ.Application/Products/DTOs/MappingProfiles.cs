using AutoMapper;
using CartIQ.Application.Products.DTOs.Mappers;
using CartIQ.Application.Receipts.DTOs;
using CartIQ.Application.Receipts.DTOs.Mappers;
using CartIQ.Domain.Entities;
using CartIQ.Domain.Entities.Products;

namespace CartIQ.Application.Products.DTOs;

public class MappingProfile : Profile 
{
    public MappingProfile()
    {
        CreateMap<Product, ProductDto>()
            .ConvertUsing<ProductDtoConverter>();
    }
}