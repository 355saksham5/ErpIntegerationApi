using AutoMapper;
using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;

namespace ErpIntegerationApi.MapperProfiles
{
    public class ProductRelatedMappingProfiles : Profile
    {
        public ProductRelatedMappingProfiles()
        {
            CreateMap<CreateCategoryDto, Category>();
            CreateMap<UpdateCategoryRequestDto, Category>();
        }
    }
}
